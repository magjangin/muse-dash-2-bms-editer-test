using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace bms_editer.Services;

public sealed unsafe partial class KeySoundPlayer
{
    private void StartAudioWorker()
    {
        _playbackThread = new Thread(AudioLoop)
        {
            IsBackground = true,
            Name = "KeySoundPlayer_Mixer",

            // 믹서가 밀리면 소리가 끊긴다. 일은 짧으니 우선순위를 올려도 다른 쪽에 부담이 없다.
            Priority = ThreadPriority.AboveNormal,
        };
        _playbackThread.Start();
    }

    private void AudioLoop()
    {
        var shortBuffer = new short[BufferFrames * Channels];
        var currentBufferIndex = 0;
        var silentBuffersCount = 0;

        while (!_isDisposed)
        {
            // 백그라운드 스레드의 예외는 프로세스를 그대로 끝낸다. 소리만 포기하고 앱은 살린다.
            try
            {
                MixOneBuffer(shortBuffer, ref currentBufferIndex, ref silentBuffersCount);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"키음 믹서 오류: {ex}");
                StopAll();
                CloseWaveOut();
                Thread.Sleep(100);
            }
        }

        CloseWaveOut();
    }

    private void DrainPendingVoices()
    {
        var stopGen = _stopGeneration;
        if (stopGen != _observedStopGeneration)
        {
            _activeVoices.Clear();
            _observedStopGeneration = stopGen;
        }

        while (_pendingVoices.TryDequeue(out var voice))
        {
            while (_activeVoices.Count >= MaxActiveVoices)
                _activeVoices.RemoveAt(0);

            _activeVoices.Add(voice);
        }
    }

    private void MixOneBuffer(short[] shortBuffer, ref int currentBufferIndex, ref int silentBuffersCount)
    {
        DrainPendingVoices();
        var hasVoices = _activeVoices.Count > 0;

        if (!hasVoices && silentBuffersCount >= BufferCount && AreAllHeadersDone())
        {
            // 활성 보이스가 없고 잔여 버퍼도 모두 재생 완료된 경우 대기
            CloseWaveOut();
            _wakeEvent.WaitOne(500);
            return;
        }

        if (!EnsureWaveOutOpen())
        {
            // 장치를 못 열면 보이스가 소비되지 않고 쌓이다가, 장치가 돌아오는 순간 한꺼번에 터진다.
            StopAll();
            _activeVoices.Clear();
            Thread.Sleep(30);
            return;
        }

        var hdr = (WaveHeader*)_headerPtrs[currentBufferIndex];

        // 현재 버퍼가 재생 완료될 때까지 대기
        if ((hdr->Flags & WHDR_DONE) == 0 && (hdr->Flags & WHDR_PREPARED) != 0)
        {
            Thread.Sleep(3);
            return;
        }

        // 대기 중 들어온 보이스까지 함께 믹싱
        DrainPendingVoices();

        // 믹싱 버퍼 초기화
        Array.Clear(shortBuffer, 0, shortBuffer.Length);

        var gain = _gain;
        var mixedAnyVoice = _activeVoices.Count > 0;

        for (var v = _activeVoices.Count - 1; v >= 0; v--)
        {
            var voice = _activeVoices[v];
            var remainingSamples = voice.Samples.Length - voice.Position;
            var samplesToCopy = Math.Min(remainingSamples, shortBuffer.Length);

            if (gain == 0)
            {
                // 음소거 상태: 샘플 연산 건너뛰고 위치만 전진
                voice.Position += samplesToCopy;
            }
            else if (gain == 256)
            {
                // 기본 볼륨(100%): 곱셈 및 비트 쉬프트 생략 Fast Path
                for (var i = 0; i < samplesToCopy; i++)
                {
                    var mixed = shortBuffer[i] + voice.Samples[voice.Position + i];
                    shortBuffer[i] = (short)Math.Clamp(mixed, short.MinValue, short.MaxValue);
                }
                voice.Position += samplesToCopy;
            }
            else
            {
                // 볼륨 스케일링
                for (var i = 0; i < samplesToCopy; i++)
                {
                    var mixed = shortBuffer[i] + ((voice.Samples[voice.Position + i] * gain) >> 8);
                    shortBuffer[i] = (short)Math.Clamp(mixed, short.MinValue, short.MaxValue);
                }
                voice.Position += samplesToCopy;
            }

            if (voice.Position >= voice.Samples.Length)
            {
                // 순서가 필요 없으므로 마지막 원소와 맞바꿔 O(1) 제거
                var last = _activeVoices.Count - 1;
                _activeVoices[v] = _activeVoices[last];
                _activeVoices.RemoveAt(last);
            }
        }

        silentBuffersCount = mixedAnyVoice ? 0 : silentBuffersCount + 1;

        if (AudioOutput.Muted)
            Array.Clear(shortBuffer);

        // short[] 를 네이티브 버퍼에 바로 복사 (중간 byte[] 복사 제거)
        Marshal.Copy(shortBuffer, 0, _buffers[currentBufferIndex], shortBuffer.Length);

        // 헤더는 EnsureWaveOutOpen 에서 1회 Prepare 되었으므로 그대로 재사용한다.
        hdr->BytesRecorded = 0;
        hdr->Flags &= ~WHDR_DONE;
        var writeRes = WaveOutWrite(_waveOut, _headerPtrs[currentBufferIndex], sizeof(WaveHeader));
        if (writeRes != 0)
        {
            // 장치 분리(이어폰 탈착) 또는 절전 모드 복귀 시 드라이버 오류 발생하면 핸들 닫고 리셋
            CloseWaveOut();
            return;
        }

        currentBufferIndex = (currentBufferIndex + 1) % BufferCount;
    }

    private bool EnsureWaveOutOpen()
    {
        if (_waveOut != IntPtr.Zero)
            return true;

        try
        {
            var format = new WaveFormat
            {
                FormatTag = 1,
                Channels = Channels,
                SamplesPerSec = SampleRate,
                BitsPerSample = BitsPerSample,
                BlockAlign = (short)BlockAlign,
                AvgBytesPerSec = SampleRate * BlockAlign,
                Size = 0,
            };

            var res = WaveOutOpen(out _waveOut, -1, ref format, IntPtr.Zero, IntPtr.Zero, 0);
            if (res != 0 || _waveOut == IntPtr.Zero)
                return false;

            for (var i = 0; i < BufferCount; i++)
            {
                var hdr = (WaveHeader*)_headerPtrs[i];
                hdr->Data = _buffers[i];
                hdr->BufferLength = BufferFrames * BlockAlign;
                hdr->BytesRecorded = 0;
                hdr->Flags = 0;
                if (WaveOutPrepareHeader(_waveOut, _headerPtrs[i], sizeof(WaveHeader)) != 0)
                {
                    CloseWaveOut();
                    return false;
                }
                hdr->Flags |= WHDR_DONE;
            }

            return true;
        }
        catch
        {
            CloseWaveOut();
            return false;
        }
    }

    private void CloseWaveOut()
    {
        if (_waveOut == IntPtr.Zero)
            return;

        try
        {
            WaveOutReset(_waveOut);

            for (var i = 0; i < BufferCount; i++)
            {
                var hdr = (WaveHeader*)_headerPtrs[i];
                if ((hdr->Flags & WHDR_PREPARED) != 0)
                {
                    WaveOutUnprepareHeader(_waveOut, _headerPtrs[i], sizeof(WaveHeader));
                }
            }

            WaveOutClose(_waveOut);
        }
        catch
        {
            // 무시
        }
        finally
        {
            _waveOut = IntPtr.Zero;
        }
    }

    private bool AreAllHeadersDone()
    {
        for (var i = 0; i < BufferCount; i++)
        {
            var hdr = (WaveHeader*)_headerPtrs[i];
            if ((hdr->Flags & WHDR_PREPARED) != 0 && (hdr->Flags & WHDR_DONE) == 0)
                return false;
        }

        return true;
    }

    private const int WHDR_DONE = 0x00000001;
    private const int WHDR_PREPARED = 0x00000002;

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveFormat
    {
        public short FormatTag;
        public short Channels;
        public int SamplesPerSec;
        public int AvgBytesPerSec;
        public short BlockAlign;
        public short BitsPerSample;
        public short Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        public IntPtr Data;
        public int BufferLength;
        public int BytesRecorded;
        public IntPtr User;
        public int Flags;
        public int Loops;
        public IntPtr Next;
        public IntPtr Reserved;
    }

    [LibraryImport("winmm.dll", EntryPoint = "waveOutOpen")]
    private static partial int WaveOutOpen(out IntPtr hWaveOut, int deviceId, ref WaveFormat format, IntPtr callback, IntPtr instance, int flags);

    [LibraryImport("winmm.dll", EntryPoint = "waveOutPrepareHeader")]
    private static partial int WaveOutPrepareHeader(IntPtr hWaveOut, IntPtr header, int headerSize);

    [LibraryImport("winmm.dll", EntryPoint = "waveOutWrite")]
    private static partial int WaveOutWrite(IntPtr hWaveOut, IntPtr header, int headerSize);

    [LibraryImport("winmm.dll", EntryPoint = "waveOutReset")]
    private static partial int WaveOutReset(IntPtr hWaveOut);

    [LibraryImport("winmm.dll", EntryPoint = "waveOutUnprepareHeader")]
    private static partial int WaveOutUnprepareHeader(IntPtr hWaveOut, IntPtr header, int headerSize);

    [LibraryImport("winmm.dll", EntryPoint = "waveOutClose")]
    private static partial int WaveOutClose(IntPtr hWaveOut);

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int PlaySound(string pszSound, IntPtr hmod, int fdwSound);
}
