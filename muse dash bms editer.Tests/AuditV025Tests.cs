using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Threading.Tasks;
using bms_editer.Models;
using bms_editer.Services;
using bms_editer.ViewModels;
using Xunit;

namespace bms_editer.Tests;

// v0.2.5 업스트림(v0.2.0·v0.2.1) 통합 및 심층 감사 회귀 테스트.
// 모두 임시 폴더에서만 동작하며 사용자 데이터 폴더를 건드리지 않는다.
public sealed class AuditV025Tests : IDisposable
{
    private readonly string _tempDir;

    public AuditV025Tests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "bms-audit025-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                foreach (var file in Directory.EnumerateFiles(_tempDir, "*", SearchOption.AllDirectories))
                {
                    try { File.SetAttributes(file, FileAttributes.Normal); } catch { }
                }
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // 임시 폴더 정리 실패 무시
        }
    }

    [Fact]
    public void BulkObservableCollection_AddRangeAndReplaceAll_SingleResetEvent()
    {
        var collection = new BulkObservableCollection<string>();
        var events = new List<NotifyCollectionChangedAction>();
        collection.CollectionChanged += (_, e) => events.Add(e.Action);

        collection.AddRange(new[] { "A", "B", "C" });
        collection.ReplaceAll(new[] { "X", "Y" });

        Assert.Equal(new[] { NotifyCollectionChangedAction.Reset, NotifyCollectionChangedAction.Reset }, events);
        Assert.Equal(new[] { "X", "Y" }, collection);
    }

    [Fact]
    public void KeySoundPlayer_Volume_ZeroAndFull_Safe()
    {
        using var player = new KeySoundPlayer();
        player.Volume = 0.0;
        Assert.Equal(0.0, player.Volume);

        player.Volume = 1.0;
        Assert.Equal(1.0, player.Volume);
    }

    [Fact]
    public void BmsChart_WavAndBpmTables_AreCaseInsensitive()
    {
        var chart = new BmsChart();
        chart.WavTable["0a"] = "note.wav";
        chart.BpmTable["1f"] = 185.5;

        Assert.Equal("note.wav", chart.WavTable["0A"]);
        Assert.Equal(185.5, chart.BpmTable["1F"]);
    }

    [Fact]
    public void ChartTimeline_UniformFastPath_And_HugeMeasurePosition_NoOverflow()
    {
        var uniform = ChartTimeline.Uniform(120.0);
        Assert.Equal(4.0, uniform.SecondsAt(2.0), 6);
        Assert.Equal(2.0, uniform.MeasurePositionAt(4.0), 6);

        var varied = new ChartTimeline(
            120.0,
            new Dictionary<int, double> { [0] = 1.0 },
            new List<BpmChange> { new(0, 0.5, 240.0) });

        var hugeSeconds = varied.SecondsAt(1e15);
        Assert.True(double.IsFinite(hugeSeconds) && hugeSeconds > 0);
    }

    [Fact]
    public void ChartTimeline_ConcurrentMultiThreadAccess_WithBpmChanges_ThreadSafe()
    {
        var changes = new List<BpmChange>();
        for (var m = 0; m < 64; m++)
            changes.Add(new BpmChange(m, 0.5, 120.0 + (m % 4) * 30.0));

        var timeline = new ChartTimeline(120.0, new Dictionary<int, double> { [1] = 0.75 }, changes);

        Parallel.For(0, 500, i =>
        {
            var pos = (i % 80) + 0.25;
            var sec = timeline.SecondsAt(pos);
            var back = timeline.MeasurePositionAt(sec);
            Assert.True(double.IsFinite(sec) && sec >= 0);
            Assert.True(Math.Abs(pos - back) < 1e-4);
        });
    }

    [Fact]
    public void OggPeakLoader_TruncatedPcmAndNaNDuration_DoesNotThrow()
    {
        var truncated = new OggAudioData(new byte[8], 44100, 2, double.NaN);
        var waveform = OggPeakLoader.Load(truncated, peaksPerSecond: double.NaN);

        Assert.NotNull(waveform);
        Assert.InRange(waveform.Peaks.Length, 32, 100000);

        var (from, to) = OggPeakLoader.GetBucketRange(double.NaN, double.PositiveInfinity, waveform.Peaks.Length);
        Assert.True(from >= 0 && to <= waveform.Peaks.Length && from < to);
    }

    [Fact]
    public void GridFitAdvisor_NaNOffsetOrAttack_DoesNotPoisonSections()
    {
        var timeline = ChartTimeline.Uniform(120.0);
        var attacks = new[]
        {
            new AudioAttack(double.NaN, 1.0f),
            new AudioAttack(0.5, float.NaN),
            new AudioAttack(1.0, 0.8f),
        };

        var nanReport = GridFitAdvisor.Measure(attacks, timeline, double.NaN);
        Assert.Empty(nanReport.Sections);

        var normalReport = GridFitAdvisor.Measure(attacks, timeline, 0.0);
        Assert.Equal(3, normalReport.AttackCount);
    }

    [Fact]
    public void FolderMedia_InvalidOrMissingPath_ReturnsNull()
    {
        Assert.Null(FolderMedia.FindBestFile("", FolderMedia.AudioExtensions));
        Assert.Null(FolderMedia.FindBestFile(Path.Combine(_tempDir, "missing-\0-invalid"), FolderMedia.AudioExtensions));
    }

    [Fact]
    public void NoteIconImporter_OverwritesReadOnlyDestinationFile()
    {
        var sourceDir = Path.Combine(_tempDir, "src");
        var targetDir = Path.Combine(_tempDir, "dst");
        Directory.CreateDirectory(sourceDir);
        Directory.CreateDirectory(targetDir);

        var srcPng = Path.Combine(sourceDir, "0102_road.png");
        File.WriteAllBytes(srcPng, new byte[] { 1, 2, 3, 4 });

        var readOnlyDst = Path.Combine(targetDir, "010201.png");
        File.WriteAllBytes(readOnlyDst, new byte[] { 9, 9 });
        File.SetAttributes(readOnlyDst, FileAttributes.ReadOnly);

        var result = NoteIconImporter.Import(sourceDir, targetDir);

        Assert.True(result.Written >= 3);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, File.ReadAllBytes(readOnlyDst));
        Assert.False((File.GetAttributes(readOnlyDst) & FileAttributes.ReadOnly) != 0);
    }

    [Fact]
    public void OggAudioPlayer_ZeroChannelsOrNaNPlay_DoesNotThrow()
    {
        using var zeroPlayer = new OggAudioPlayer(new OggAudioData(new byte[64], 44100, 0, 1.0));
        zeroPlayer.Play(0.0, 1.0);
        Assert.Null(zeroPlayer.GetPlayedSeconds());
        Assert.False(zeroPlayer.IsPlaybackFinished);

        using var emptyPlayer = new OggAudioPlayer(new OggAudioData(Array.Empty<byte>(), 44100, 2, 0.0));
        emptyPlayer.Play(double.NaN, double.NaN);
        emptyPlayer.Stop();
    }
}
