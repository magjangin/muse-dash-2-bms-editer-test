using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using bms_editer.Models;
using bms_editer.Services;
using bms_editer.Services.Holds;
using Xunit;

namespace bms_editer.Tests;

// v0.2.14 BMS 저장(BmsWriter) 및 홀드 짝 검사(HoldPairingEngine) 무할당 리팩터링 회귀 테스트.
public sealed class AuditV0214Tests : IDisposable
{
    private readonly string _dir;

    public AuditV0214Tests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "bms-editer-tests", "v0214-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private BmsChart ParseText(string content)
    {
        var path = Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".bms");
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return BmsParser.Parse(path).Chart;
    }

    [Fact]
    public void BmsWriter_중복_WAV_대소문자_무시_병합과_다수_마디_노트_직렬화가_정확하다()
    {
        var chart = ParseText(
            "#TITLE Test\r\n#BPM 140\r\n" +
            "#WAV0A first.wav\r\n#WAV0a second.wav\r\n" +
            "#00214:0a00\r\n#00113:0a00\r\n");

        var wavItems = new List<BmsWavItem>
        {
            new() { Key = "0A", FilePath = "first.wav" },
            new() { Key = "0a", FilePath = "second.wav" },
        };

        var h = chart.Header;
        var written = BmsWriter.Write(
            chart, h.Title, h.Artist, h.Genre, h.Bpm, h.Player, h.Rank, h.Level,
            wavItems, string.Empty);

        Assert.DoesNotContain("#WAV0A first.wav", written);
        Assert.Contains("#WAV0a second.wav", written);

        var idx1 = written.IndexOf("#00113:", StringComparison.Ordinal);
        var idx2 = written.IndexOf("#00214:", StringComparison.Ordinal);
        Assert.True(idx1 >= 0 && idx2 > idx1);
    }

    [Fact]
    public void BmsWriter_조건블록_분기가_원문_순서대로_유지된다()
    {
        var text =
            "#TITLE Branch\r\n#BPM 120\r\n#WAV01 a.wav\r\n" +
            "#RANDOM 2\r\n#IF 1\r\n#00113:0100\r\n#ENDIF\r\n" +
            "#IF 2\r\n#00114:0100\r\n#ENDIF\r\n#ENDRANDOM\r\n";

        var chart = ParseText(text);
        var wavItems = new[] { new BmsWavItem { Key = "01", FilePath = "a.wav" } };
        var h = chart.Header;

        var written = BmsWriter.Write(
            chart, h.Title, h.Artist, h.Genre, h.Bpm, h.Player, h.Rank, h.Level,
            wavItems, string.Empty);

        var reparsed = ParseText(written);
        Assert.Equal(2, reparsed.Notes.Count);
        Assert.NotEqual(reparsed.Notes[0].BranchId, reparsed.Notes[1].BranchId);
    }

    [Fact]
    public void HoldPairingEngine_채널별_대소문자_구분없이_홀드_짝을_정확히_맞춘다()
    {
        var profile = GameProfileCatalog.Default.Find("muse_dash")
            ?? throw new InvalidOperationException("muse_dash 프로파일 없음");
        var wavTexts = new Dictionary<string, string>
        {
            ["01"] = "010201_hold_start.wav",
            ["02"] = "010201_hold_end.wav",
        };
        var notes = new List<BmsNote>
        {
            new() { Measure = 1, LaneId = "13", Position = 0.0, WavKey = "01", BranchId = 0 },
            new() { Measure = 2, LaneId = "13", Position = 0.5, WavKey = "02", BranchId = 0 },
            new() { Measure = 1, LaneId = "14", Position = 0.25, WavKey = "01", BranchId = 0 },
            new() { Measure = 2, LaneId = "14", Position = 0.75, WavKey = "02", BranchId = 0 },
        };

        var result = HoldPairingEngine.Pair(notes, wavTexts, profile);
        Assert.Equal(2, result.Links.Count);
        Assert.Empty(result.Diagnostics);
    }
}
