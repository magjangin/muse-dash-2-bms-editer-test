using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using bms_editer.Models;
using bms_editer.Services;
using bms_editer.ViewModels;
using Xunit;

namespace bms_editer.Tests;

// v0.2.6 오디오 수명주기·포인터 캡처·UI 재진입·경계 예외 보강 회귀 테스트.
// 모두 임시 폴더에서만 실행되며 사용자 데이터 폴더를 건드리지 않는다.
public sealed class AuditV026Tests : IDisposable
{
    private readonly string _tempDir;

    public AuditV026Tests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "bms-audit026-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }
        catch
        {
            // 임시 폴더 정리 실패 무시
        }
    }

    [Fact]
    public void ClearAudio_ResetsAllAudioState_AndCancelsPendingState()
    {
        using var vm = new MainWindowViewModel();
        vm.OggFileName = "prev.ogg";
        vm.OggPeaks = new[] { 0.25f, 0.75f };
        vm.OggOnsets = new[] { 0.1f, 0.9f };
        vm.OggDurationSeconds = 123.4;
        vm.AutoBpmText = "iBMSC 140.00 · 정밀 140.00";
        vm.IsLoadingOgg = true;

        vm.ClearAudio();

        Assert.Null(vm.OggFileName);
        Assert.Null(vm.OggPeaks);
        Assert.Null(vm.OggOnsets);
        Assert.Equal(0.0, vm.OggDurationSeconds);
        Assert.Equal(MainWindowViewModel.AutoBpmNoAudioText, vm.AutoBpmText);
        Assert.False(vm.IsLoadingOgg);
    }

    [Fact]
    public void UndoRedo_PreservesCaseInsensitiveWavTable()
    {
        using var vm = new MainWindowViewModel();
        var chartPath = Path.Combine(_tempDir, "case.bms");
        File.WriteAllText(chartPath,
            "#TITLE CaseTest\r\n" +
            "#BPM 120\r\n" +
            "#WAV0A test_a.wav\r\n" +
            "#WAV0B test_b.wav\r\n" +
            "#00013:0A00\r\n",
            new UTF8Encoding(false));

        Assert.True(vm.LoadBms(chartPath));
        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("14", 0, 0.5));
        vm.UndoCommand.Execute(null);

        Assert.True(vm.Chart.WavTable.ContainsKey("0a"));
        Assert.True(vm.Chart.WavTable.ContainsKey("0A"));
    }

    [Fact]
    public void NoteIconPixels_Clean_InvalidDimensionsOrShortBuffer_ReturnsNull()
    {
        Assert.Null(NoteIconPixels.Clean(Array.Empty<byte>(), 0, 10, 40));
        Assert.Null(NoteIconPixels.Clean(Array.Empty<byte>(), 10, 0, 40));
        Assert.Null(NoteIconPixels.Clean(new byte[100], 10, 10, 32));
        Assert.Null(NoteIconPixels.Clean(new byte[10], 10, 10, 40));
    }

    [Fact]
    public void WavKey_Format_ZeroWidthOrNegativeValue_Safe()
    {
        Assert.Equal(string.Empty, WavKey.Format(1, 0));
        Assert.Equal(string.Empty, WavKey.Format(1, -2));
        Assert.Equal("00", WavKey.Format(-5, 2));
        Assert.Equal("001", WavKey.Format(1, 3));
    }

    [Fact]
    public void SceneWavResolver_ResolveToggle_NonNumericScene_ReturnsNullWithFailure()
    {
        var resolver = new SceneWavResolver(
            Array.Empty<BmsWavItem>(),
            Array.Empty<string>(),
            keyWidth: 2,
            chartFolder: _tempDir,
            fileExists: _ => false);

        var key = resolver.ResolveToggle("XY", out var failure);

        Assert.Null(key);
        Assert.False(string.IsNullOrWhiteSpace(failure));
    }

    [Fact]
    public async Task Downmix_BareFileNameOrMissingOgg_ClearsPreviousAudio()
    {
        var songDir = Path.Combine(_tempDir, "no_ogg_song");
        Directory.CreateDirectory(songDir);
        var chartPath = Path.Combine(songDir, "chart.bms");
        File.WriteAllText(chartPath,
            "#TITLE NoOgg\r\n" +
            "#BPM 120\r\n" +
            "#WAV01 a.wav\r\n" +
            "#00111:0100\r\n",
            new UTF8Encoding(false));

        using var vm = new MainWindowViewModel();
        vm.OggFileName = "old_song.ogg";
        vm.OggPeaks = new[] { 0.4f, 0.8f };
        vm.OggDurationSeconds = 99.0;

        var report = await vm.ImportKeyboardChartAsync(chartPath);

        Assert.NotNull(report);
        Assert.Null(vm.OggFileName);
        Assert.Null(vm.OggPeaks);
        Assert.Equal(0.0, vm.OggDurationSeconds);
    }

    [Fact]
    public void BmsParser_Parse_InvalidMediaPathCharacters_DoesNotThrow()
    {
        var chartPath = Path.Combine(_tempDir, "bad_media.bms");
        File.WriteAllText(chartPath,
            "#TITLE BadMedia\r\n" +
            "#BPM 120\r\n" +
            "#WAV01 bad|name*?.wav\r\n" +
            "#00013:0100\r\n",
            new UTF8Encoding(false));

        var parsed = BmsParser.Parse(chartPath);

        Assert.NotNull(parsed);
        Assert.Single(parsed.WavItems);
        Assert.Single(parsed.Chart.Notes);
    }
}
