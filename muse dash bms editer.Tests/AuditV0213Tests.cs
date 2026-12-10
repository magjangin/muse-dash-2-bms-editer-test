using System.Collections.Generic;
using bms_editer.Services;
using Xunit;

namespace bms_editer.Tests;

// v0.2.13 IDisposable/오디오/그래픽 리소스 수명주기 및 스레드 안전성 회귀 테스트.
public sealed class AuditV0213Tests
{
    [Fact]
    public void OggAudioPlayer_Dispose_이후_Play와_이중_Dispose가_안전하다()
    {
        var data = new OggAudioData(new byte[44100 * 4], 44100, 2, 1.0);
        var player = new OggAudioPlayer(data);

        player.Dispose();

        var ex = Record.Exception(() =>
        {
            player.Play(0.0, 1.0);
            player.Stop();
            player.Dispose();
        });
        Assert.Null(ex);
        Assert.False(player.IsPlaybackFinished);
        Assert.Null(player.GetPlayedSeconds());
    }

    [Fact]
    public void OggAudioPlayer_빈_PCM_데이터에서는_장치를_열지_않고_안전하게_무시한다()
    {
        var data = new OggAudioData(System.Array.Empty<byte>(), 44100, 2, 0.0);
        using var player = new OggAudioPlayer(data);

        var ex = Record.Exception(() => player.Play(double.NaN, double.NaN));
        Assert.Null(ex);
        Assert.Null(player.GetPlayedSeconds());
    }

    [Fact]
    public void NoteIconCatalog_Dispose_이후_Build는_빈_사전을_반환하고_이중_Dispose가_안전하다()
    {
        var catalog = new NoteIconCatalog("nonexistent-folder");
        catalog.Dispose();

        var result = catalog.Build(new Dictionary<string, string>
        {
            ["01"] = "011001_normal.wav",
        });

        Assert.Empty(result);

        var ex = Record.Exception(() => catalog.Dispose());
        Assert.Null(ex);
    }
}
