using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace bms_editer.Services;

// 키음(WAV/OGG) 다중 믹싱 재생기.
//
// 1. PCM 사전 디코딩 및 메모리 캐싱으로 디스크 I/O 없이 즉시 발음.
// 2. 여러 키음(화음 또는 빠른 연속타)이 동시에 들어와도 앞 소리가 잘리지 않고
//    합산(Clamping Mix)되어 함께 울리는 폴리포닉(다중 채널) 믹싱 지원.
public sealed unsafe partial class KeySoundPlayer : IDisposable
{
    private sealed class Voice
    {
        public short[] Samples { get; }
        public int Position { get; set; }

        public Voice(short[] samples)
        {
            Samples = samples;
            Position = 0;
        }
    }

    // Lazy 로 감싼다. 미리 읽기와 재생이 같은 파일을 동시에 집어도 디코딩은 한 번만 돈다.
    private readonly ConcurrentDictionary<string, Lazy<PcmAudioData?>> _cache = new(StringComparer.OrdinalIgnoreCase);

    // 지금 백그라운드에서 읽는 중인 재생 요청. 같은 파일이 연달아 와도 한 번만 울린다.
    private readonly ConcurrentDictionary<string, byte> _pendingPlays = new(StringComparer.OrdinalIgnoreCase);

    // 파일이 없다고 확인한 시각 + 다시 볼 때까지의 여유. (값은 Environment.TickCount64 기준)
    private readonly ConcurrentDictionary<string, long> _missingUntil = new(StringComparer.OrdinalIgnoreCase);

    // 없는 파일을 이만큼 지나서 다시 확인한다. 나중에 폴더를 넣어도 앱을 다시 켤 필요가 없고(U-13),
    // 키음 폴더를 빠뜨린 차트에서 노트마다 디스크를 두드리지도 않는다.
    private const long MissingRetryMilliseconds = 2000;
    private readonly List<Voice> _activeVoices = new();
    private readonly ConcurrentQueue<Voice> _pendingVoices = new();
    private readonly object _preloadLock = new();
    private CancellationTokenSource? _preloadCts;
    private long _cacheGeneration;
    private volatile int _stopGeneration;
    private int _observedStopGeneration;

    // 약 23ms. 버퍼 세 개가 앞서 나가 있으므로 이 값이 곧 키음이 늦게 들리는 양이다.
    // 예전에는 40ms 라 노트보다 최대 120ms 늦게 들렸다.
    private const int BufferFrames = 1024;
    private const int BufferCount = 3;
    private const int SampleRate = 44100;
    private const short Channels = 2;
    private const short BitsPerSample = 16;
    private const int BlockAlign = Channels * (BitsPerSample / 8);

    public const int MaxActiveVoices = 64;

    private IntPtr _waveOut = IntPtr.Zero;
    private readonly IntPtr[] _buffers = new IntPtr[BufferCount];
    private readonly IntPtr[] _headerPtrs = new IntPtr[BufferCount];
    private Thread? _playbackThread;
    private readonly AutoResetEvent _wakeEvent = new(false);
    private int _disposedFlag;
    private volatile bool _isDisposed;

    // 256 이 원음. 믹서 스레드가 읽으므로 한 번에 읽히는 정수로 둔다.
    private volatile int _gain = 256;

    // 0.0 ~ 1.0
    public double Volume
    {
        get => _gain / 256.0;
        set => _gain = double.IsFinite(value)
            ? (int)Math.Round(Math.Clamp(value, 0.0, 1.0) * 256)
            : 256;
    }

    public KeySoundPlayer()
    {
        for (var i = 0; i < BufferCount; i++)
        {
            _buffers[i] = Marshal.AllocHGlobal(BufferFrames * BlockAlign);
            _headerPtrs[i] = Marshal.AllocHGlobal(sizeof(WaveHeader));
            var hdr = (WaveHeader*)_headerPtrs[i];
            hdr->Data = _buffers[i];
            hdr->BufferLength = BufferFrames * BlockAlign;
            hdr->BytesRecorded = 0;
            hdr->User = IntPtr.Zero;
            hdr->Flags = WHDR_DONE;
            hdr->Loops = 0;
            hdr->Next = IntPtr.Zero;
            hdr->Reserved = IntPtr.Zero;
        }

        StartAudioWorker();
    }

    public void Preload(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return;
        GetOrLoad(filePath);
    }

    // 디코딩 결과를 경로별로 기억한다. 단 **파일이 없어서** 못 읽은 것은 기억하지 않는다.
    //
    // 예전에는 "파일 없음"도 null 로 기억해서, 차트를 연 뒤(또는 건반 BMS 가져오기 뒤)
    // 씬 WAV 폴더를 넣어도 앱을 다시 켜기 전까지 그 키음이 영영 안 들렸다(usability_review U-13).
    //
    // 파일은 있는데 디코딩이 실패한 것도 **영구히** 기억하지 않는다(v0.1.8). 실패의 흔한 원인이
    // "다른 프로그램이 쥐고 있음"(DAW 가 다시 내보내는 중, OneDrive·백신이 잠깐 잠금)이라,
    // 예전에는 그 순간 한 번 실패하면 차트를 다시 열 때까지 그 키음이 안 들렸다.
    // 대신 없는 파일과 같이 잠깐(MissingRetryMilliseconds) 쉬었다가 다시 읽는다.
    public PcmAudioData? GetOrLoad(string filePath)
    {
        if (_cache.TryGetValue(filePath, out var cached))
            return cached.Value;

        if (!File.Exists(filePath))
            return null;

        var lazy = _cache.GetOrAdd(filePath, static path => new Lazy<PcmAudioData?>(() => WavDecoder.Decode(path)));
        var value = lazy.Value;
        if (value is null)
        {
            // 같은 Lazy 일 때만 뺀다. 그사이 ClearCache 뒤 새로 들어온 항목을 지우면 안 된다.
            _cache.TryRemove(KeyValuePair.Create(filePath, lazy));
            _missingUntil[filePath] = Environment.TickCount64 + MissingRetryMilliseconds;
        }

        return value;
    }

    // 다른 차트를 열 때 이전 곡의 키음 PCM 이 메모리에 남지 않도록 비운다.
    public void ClearCache()
    {
        Interlocked.Increment(ref _cacheGeneration);
        CancelPreload();
        StopAll();
        _cache.Clear();
        _pendingPlays.Clear();
        _missingUntil.Clear();
    }

    private CancellationToken? ResetPreloadToken()
    {
        lock (_preloadLock)
        {
            _preloadCts?.Cancel();
            _preloadCts?.Dispose();
            if (_isDisposed)
            {
                _preloadCts = null;
                return null;
            }

            _preloadCts = new CancellationTokenSource();
            return _preloadCts.Token;
        }
    }

    private void CancelPreload()
    {
        lock (_preloadLock)
        {
            _preloadCts?.Cancel();
            _preloadCts?.Dispose();
            _preloadCts = null;
        }
    }

    public void PreloadAsync(IEnumerable<string> filePaths)
    {
        if (_isDisposed)
            return;

        var snapshot = filePaths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (snapshot.Length == 0)
            return;

        var tokenValue = ResetPreloadToken();
        if (tokenValue is not { } token)
            return;

        var generation = Interlocked.Read(ref _cacheGeneration);

        Task.Run(() =>
        {
            if (_isDisposed || token.IsCancellationRequested || Interlocked.Read(ref _cacheGeneration) != generation)
                return;

            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2),
                CancellationToken = token,
            };

            try
            {
                // 키음이 수백 개인 차트가 흔하다. 하나씩 읽으면 재생을 눌렀을 때까지 다 못 읽는다.
                Parallel.ForEach(snapshot, options, (path, state) =>
                {
                    if (_isDisposed || token.IsCancellationRequested || Interlocked.Read(ref _cacheGeneration) != generation)
                    {
                        state.Stop();
                        return;
                    }

                    Preload(path);
                });
            }
            catch (OperationCanceledException)
            {
                // 차트가 바뀌거나 닫히면 이전 프리로드를 조용히 멈춘다.
            }
            catch (ObjectDisposedException)
            {
                // ClearCache/Dispose 와 시작 시점이 겹쳐 토큰 소스가 먼저 해제된 경우 조용히 종료한다.
            }
        });
    }

    // UI 스레드에서 부른다. **여기서 디스크를 건드리지 않는다.**
    //
    // 예전에는 처음 듣는 키음이면 재생 타이머 안에서 파일을 읽고 디코딩했다. 그동안 커서가 멈췄다.
    // 파일이 없는 키음은 노트가 지나갈 때마다 File.Exists 와 PlaySound 로 디스크를 다시 봤다.
    public void Play(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || _isDisposed)
            return;

        if (_cache.TryGetValue(filePath, out var entry) && entry.IsValueCreated)
        {
            PlayDecoded(filePath, entry.Value);
            return;
        }

        if (_missingUntil.TryGetValue(filePath, out var retryAt) && Environment.TickCount64 < retryAt)
            return;

        var generation = Interlocked.Read(ref _cacheGeneration);
        if (_pendingPlays.TryAdd(filePath, 0))
            Task.Run(() => LoadAndPlay(filePath, generation));
    }

    private void LoadAndPlay(string filePath, long generation)
    {
        try
        {
            if (_isDisposed || Interlocked.Read(ref _cacheGeneration) != generation)
                return;

            var pcm = GetOrLoad(filePath);
            if (_isDisposed || Interlocked.Read(ref _cacheGeneration) != generation)
                return;

            if (pcm is null && !File.Exists(filePath))
            {
                _missingUntil[filePath] = Environment.TickCount64 + MissingRetryMilliseconds;
                return;
            }

            PlayDecoded(filePath, pcm);
        }
        finally
        {
            _pendingPlays.TryRemove(filePath, out _);
        }
    }

    private void PlayDecoded(string filePath, PcmAudioData? pcm)
    {
        if (pcm is null || pcm.Samples.Length == 0)
        {
            // 디코딩 실패 시 OS 기본 PlaySound 로 시도. 드문 경우지만 파일을 건드리므로 UI 스레드 밖에서.
            Task.Run(() => PlaySoundFallback(filePath));
            return;
        }

        if (_isDisposed)
            return;

        _pendingVoices.Enqueue(new Voice(pcm.Samples));

        try
        {
            _wakeEvent.Set();
        }
        catch (ObjectDisposedException)
        {
            // 뒤에서 읽던 키음이 창을 닫는 순간과 겹친 경우. 울릴 곳이 없으니 그냥 끝낸다.
        }
    }

    private static void PlaySoundFallback(string filePath)
    {
        if (AudioOutput.Muted)
            return;

        try
        {
            PlaySound(filePath, IntPtr.Zero, 0x0001 | 0x0002); // SND_ASYNC | SND_NODEFAULT
        }
        catch
        {
            // 무시
        }
    }

    public void StopAll()
    {
        Interlocked.Increment(ref _stopGeneration);
        while (_pendingVoices.TryDequeue(out _)) { }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposedFlag, 1) != 0)
            return;

        _isDisposed = true;
        CancelPreload();

        try
        {
            _wakeEvent.Set();
        }
        catch (ObjectDisposedException)
        {
            // 무시
        }

        var joined = true;
        if (_playbackThread is { } thread)
        {
            try
            {
                joined = thread.Join(TimeSpan.FromSeconds(2));
            }
            catch
            {
                joined = false;
            }
        }

        if (!joined)
            return;

        CloseWaveOut();

        for (var i = 0; i < BufferCount; i++)
        {
            if (_buffers[i] != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_buffers[i]);
                _buffers[i] = IntPtr.Zero;
            }

            if (_headerPtrs[i] != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_headerPtrs[i]);
                _headerPtrs[i] = IntPtr.Zero;
            }
        }

        _wakeEvent.Dispose();
        _cache.Clear();
    }
}
