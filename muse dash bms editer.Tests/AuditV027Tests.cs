using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using bms_editer.Models;
using bms_editer.Services.Holds;
using bms_editer.ViewModels;
using bms_editer.Views.Controls;
using Xunit;

namespace bms_editer.Tests;

// v0.2.7 격자 무한루프·초저속BPM 프리징·RemoveWav 경합·예외 안전성 회귀 테스트.
public sealed class AuditV027Tests
{
    private sealed class TestTimelineControl : TimelineControlBase
    {
        public int CountGridLines(double timelineLength) =>
            EnumerateGridLines(timelineLength).Count();
    }

    [Fact]
    public void TimelineControlBase_EnumerateGridLines_ExtremeBpm_TerminatesWithoutInfiniteLoop()
    {
        var control = new TestTimelineControl
        {
            Bpm = 1_000_000.0,
            DurationSeconds = 180.0,
            BeatSplit = 16,
            GridMeasure = 4,
        };

        var lineCount = control.CountGridLines(1000.0);
        Assert.True(lineCount > 0);
        Assert.True(lineCount <= (Services.ChartTimeline.MaxMeasure + 1) * 16);
    }

    [Fact]
    public void TimelineControlBase_ComputeTimelineLength_NaNInputs_ReturnsFinite()
    {
        var len1 = TimelineControlBase.ComputeTimelineLength(double.NaN, 32, double.NaN, double.NegativeInfinity, 16, 4);
        var len2 = TimelineControlBase.ComputeTimelineLength(double.PositiveInfinity, -10, 0, 0, 16, 4);

        Assert.True(double.IsFinite(len1) && len1 >= 1.0);
        Assert.True(double.IsFinite(len2) && len2 >= 1.0);
    }

    [Fact]
    public void MainWindowViewModel_TryDetectAudioOffsetMs_TinyOrInfiniteBpm_ReturnsNull()
    {
        using var vm = new MainWindowViewModel();
        vm.OggOnsets = new[] { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f };
        vm.OggDurationSeconds = 120.0;

        vm.Bpm = 0.001; // step = 15000 > 10.0
        Assert.Null(vm.TryDetectAudioOffsetMs());

        vm.Bpm = double.PositiveInfinity;
        Assert.Null(vm.TryDetectAudioOffsetMs());
    }

    [Fact]
    public void MainWindowViewModel_GetAudioMeasureCount_HugeBpm_CapsAtMaxMeasure()
    {
        using var vm = new MainWindowViewModel();
        vm.OggDurationSeconds = 600.0;
        vm.Bpm = 1_000_000.0;

        Assert.InRange(vm.MeasureCount, 32, Services.BmsParser.MaxMeasureNumber);
        Assert.InRange(vm.MinimumMeasureCount, 32, Services.BmsParser.MaxMeasureNumber);
    }

    [Fact]
    public void MainWindowViewModel_PlaybackCursorRatio_NaNOffset_ReturnsZero()
    {
        using var vm = new MainWindowViewModel();
        vm.OggDurationSeconds = 120.0;
        vm.PlaybackPositionSeconds = 10.0;
        vm.AudioOffsetMs = double.NaN;

        Assert.Equal(0.0, vm.PlaybackCursorRatio);
    }

    [Fact]
    public async Task MainWindowViewModel_RemoveWavAsync_SelectionChangedDuringConfirm_RemovesOriginalTarget()
    {
        using var vm = new MainWindowViewModel();
        var item1 = new BmsWavItem { Key = "01", FilePath = "a.wav" };
        var item2 = new BmsWavItem { Key = "02", FilePath = "b.wav" };
        vm.Chart.WavTable["01"] = "a.wav";
        vm.Chart.WavTable["02"] = "b.wav";
        vm.WavList.AddRange(new[] { item1, item2 });
        vm.SelectedWavItem = item1;
        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("13", 0, 0.0));

        // 확인창이 떠 있는 동안 사용자가 선택을 item2 로 바꾼 상황 재현
        vm.ConfirmAsync = _ =>
        {
            vm.SelectedWavItem = item2;
            return Task.FromResult(true);
        };

        await vm.RemoveWavCommand.ExecuteAsync(null);

        Assert.False(vm.Chart.WavTable.ContainsKey("01"));
        Assert.True(vm.Chart.WavTable.ContainsKey("02"));
        Assert.DoesNotContain(item1, vm.WavList);
        Assert.Contains(item2, vm.WavList);
        Assert.Same(item2, vm.SelectedWavItem);
    }

    [Fact]
    public void MainWindowViewModel_PlaceNote_InvalidMeasureOrNaNPosition_Ignored()
    {
        using var vm = new MainWindowViewModel();
        var item = new BmsWavItem { Key = "01", FilePath = "a.wav" };
        vm.Chart.WavTable["01"] = "a.wav";
        vm.WavList.Add(item);
        vm.SelectedWavItem = item;

        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("13", -1, 0.0));
        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("13", Services.BmsParser.MaxMeasureNumber + 1, 0.0));
        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("13", 0, double.NaN));
        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("13", 0, 1.0));

        Assert.Empty(vm.Chart.Notes);
    }

    [Fact]
    public void HoldPairingEngine_IllegalCharsInWavText_DoesNotThrow()
    {
        var profile = GameProfileCatalog.Default.Find("muse_dash");
        Assert.NotNull(profile);

        var notes = new List<BmsNote>
        {
            new() { Measure = 0, Position = 0.0, LaneId = "13", WavKey = "01" },
            new() { Measure = 0, Position = 0.5, LaneId = "13", WavKey = "02" },
        };

        var wavTexts = new Dictionary<string, string>
        {
            ["01"] = "bad\0path\\010201_홀드.wav",
            ["02"] = "bad*?|name\\010201_홀드.wav",
        };

        var result = HoldPairingEngine.Pair(notes, wavTexts, profile);
        Assert.NotNull(result);
    }
}
