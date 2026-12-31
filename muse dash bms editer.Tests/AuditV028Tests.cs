using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using bms_editer.Models;
using bms_editer.Services;
using bms_editer.ViewModels;
using Xunit;

namespace bms_editer.Tests;

// v0.2.8 오디오 디코더·보이스 상한·Dispose 경합·수치/Null 안전성 회귀 테스트.
public sealed class AuditV028Tests
{
    [Fact]
    public void WavSearch_Null_및_비정상_입력과_초대형_숫자에서_예외가_나지_않는다()
    {
        Assert.Equal(string.Empty, WavSearch.CleanName(null!));
        Assert.Equal(default, WavSearch.Traits(null!));
        Assert.True(WavSearch.Matches(null!, null!, null!));
        Assert.True(WavSearch.Matches("01", "test.wav", ""));

        var overflowTraits = WavSearch.Traits("011001_999999999999번 씬.wav");
        Assert.Equal(1, overflowTraits.Scene);

        var giantSceneTraits = WavSearch.Traits("999999999999999_test.wav");
        Assert.Equal(default, giantSceneTraits);
    }

    [Fact]
    public void KeySoundPlayer_Volume_NaN은_음량_기본값으로_안전하게_복구되고_이중_Dispose도_안전하다()
    {
        var player = new KeySoundPlayer();
        player.Volume = double.NaN;
        Assert.Equal(1.0, player.Volume);

        player.Volume = double.PositiveInfinity;
        Assert.Equal(1.0, player.Volume);

        Assert.Equal(64, KeySoundPlayer.MaxActiveVoices);

        player.Dispose();
        player.Dispose();
    }

    [Fact]
    public void MainWindowViewModel_Dispose_중_ReloadNoteIcons_호출은_안전하게_무시된다()
    {
        var vm = new MainWindowViewModel();
        vm.Dispose();

        var ex = Record.Exception(() => vm.ReloadNoteIcons());
        Assert.Null(ex);
    }

    [Fact]
    public void MainWindowViewModel_Playback_NaN_스크럽은_재생위치를_오염시키지_않는다()
    {
        using var vm = new MainWindowViewModel();
        vm.OggDurationSeconds = 120.0;
        vm.PlaybackPositionSeconds = 10.0;

        vm.ScrubPreview(double.NaN);
        vm.ScrubPreview(double.NegativeInfinity);
        vm.ScrubCommit(double.PositiveInfinity);

        Assert.Equal(10.0, vm.PlaybackPositionSeconds);
        Assert.True(double.IsFinite(vm.PlaybackPositionSeconds));
    }

    [Fact]
    public void MainWindowViewModel_CopyNotesByMeasureOffset_정수_오버플로_오프셋은_안전하게_범위밖으로_처리된다()
    {
        using var vm = new MainWindowViewModel();
        var item = new BmsWavItem { Key = "01", FilePath = "a.wav" };
        vm.Chart.WavTable["01"] = "a.wav";
        vm.WavList.Add(item);
        vm.SelectedWavItem = item;
        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("13", 10, 0.0));

        var resultMax = vm.CopyNotesByMeasureOffset(vm.Chart.Notes, int.MaxValue);
        Assert.Equal(0, resultMax.Copied);
        Assert.Equal(1, resultMax.OutOfRange);

        var resultMin = vm.CopyNotesByMeasureOffset(vm.Chart.Notes, int.MinValue);
        Assert.Equal(0, resultMin.Copied);
        Assert.Equal(1, resultMin.OutOfRange);
    }

    [Fact]
    public void BmsWriter_빈_출력경로와_Null_WavKey에서도_예외없이_작성된다()
    {
        var chart = new BmsChart();
        chart.Notes.Add(new BmsNote
        {
            Measure = 0,
            LaneId = "13",
            Position = 0.0,
            WavKey = null!,
        });
        var wavs = new[]
        {
            new BmsWavItem { Key = null!, FilePath = "kick.wav" },
        };

        var bms = BmsWriter.Write(chart, "Title", "Artist", "Genre", 120.0, 0, 2, "5", wavs, string.Empty);

        Assert.Contains("#TITLE Title", bms);
        Assert.Contains("#00013:", bms);
    }

    [Fact]
    public void ChartTimeline_극단적_마디길이와_초저속_BPM에서도_NaN을_반환하지_않는다()
    {
        var lengths = new Dictionary<int, double> { [0] = 1e308 };
        var timeline = new ChartTimeline(1e-308, lengths, Array.Empty<BpmChange>());

        var sec = timeline.SecondsAt(1.5);
        var pos = timeline.MeasurePositionAt(double.MaxValue);

        Assert.True(double.IsFinite(sec));
        Assert.True(double.IsFinite(pos));

        var uniformExtreme = ChartTimeline.Uniform(1e-308);
        Assert.True(double.IsFinite(uniformExtreme.SecondsAt(1e10)));
        Assert.True(double.IsFinite(uniformExtreme.MeasurePositionAt(double.MaxValue)));
    }

    [Fact]
    public void MainWindowViewModel_RemoveNote_비정상_NaN_위치는_무시된다()
    {
        using var vm = new MainWindowViewModel();
        var item = new BmsWavItem { Key = "01", FilePath = "a.wav" };
        vm.Chart.WavTable["01"] = "a.wav";
        vm.WavList.Add(item);
        vm.SelectedWavItem = item;
        vm.PlaceNoteCommand.Execute(new NotePlacementArgs("13", 0, 0.25));

        vm.RemoveNoteCommand.Execute(new NotePlacementArgs("13", -1, 0.25));
        vm.RemoveNoteCommand.Execute(new NotePlacementArgs("13", 0, double.NaN));

        Assert.Single(vm.Chart.Notes);
    }

    [Fact]
    public async Task MainWindowViewModel_Dispose_후_LoadOggAsync_호출시_안전하게_중단되고_오염되지_않는다()
    {
        var vm = new MainWindowViewModel();
        vm.Dispose();

        var missingOgg = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid():N}.ogg");
        var loaded = await vm.LoadOggAsync(missingOgg);

        Assert.Equal(OggLoadResult.Superseded, loaded);
        Assert.False(vm.IsLoadingOgg);
        Assert.Null(vm.LastErrorMessage);
        Assert.Equal(0.0, vm.OggDurationSeconds);
    }
}
