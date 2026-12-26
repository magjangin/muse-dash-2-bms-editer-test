using System;
using System.IO;
using bms_editer.Services;
using Xunit;

namespace bms_editer.Tests;

// v0.2.18 감사 회귀 테스트: Windows 예약 장치명/끝 점 정규화, NoteIconImporter ASCII 정규식, KeySoundPlayer Dispose 후 PreloadAsync 안전성.
public sealed class AuditV0218Tests
{
    [Theory]
    [InlineData("CON", "chart")]
    [InlineData("PRN", "chart")]
    [InlineData("AUX", "chart")]
    [InlineData("NUL", "chart")]
    [InlineData("CONIN$", "chart")]
    [InlineData("CONOUT$", "chart")]
    [InlineData("CON.bms", "chart")]
    [InlineData("AUX .txt", "chart")]
    [InlineData("CONIN$.bms", "chart")]
    [InlineData("LPT9.anything", "chart")]
    [InlineData("COM1", "chart")]
    [InlineData("...", "chart")]
    [InlineData("   ", "chart")]
    [InlineData("MySong.", "MySong")]
    [InlineData("MySong. .", "MySong")]
    [InlineData("A:B/C?D", "A_B_C_D")]
    public void ToSafeFileName_예약_장치명과_끝_점을_안전하게_정규화한다(string input, string expected)
    {
        Assert.Equal(expected, MainWindow.ToSafeFileName(input));
    }

    [Fact]
    public void NoteIconImporter_비ASCII_숫자_폴더와_파일명은_매칭하지_않는다()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"bms_audit_v0218_{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(tempDir);
            // 아랍-인도 숫자(١٢) 폴더는 ASCII 장면 번호가 아니므로 소스로 인정되지 않아야 한다.
            Directory.CreateDirectory(Path.Combine(tempDir, "장면١٢"));
            File.WriteAllBytes(Path.Combine(tempDir, "١٢٣٤_road.png"), []);

            Assert.False(NoteIconImporter.LooksLikeSource(tempDir));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void KeySoundPlayer_Dispose_후_PreloadAsync와_반복_취소에도_예외가_발생하지_않는다()
    {
        var player = new KeySoundPlayer();
        try
        {
            var fakePaths = new[] { "nonexistent_a.wav", "nonexistent_b.wav", "nonexistent_c.wav" };
            for (var i = 0; i < 20; i++)
            {
                player.PreloadAsync(fakePaths);
                player.ClearCache();
            }
        }
        finally
        {
            player.Dispose();
        }

        // Dispose 이후 호출은 새 CTS 를 할당하지 않고 즉시 반환해야 한다.
        player.PreloadAsync(new[] { "nonexistent_after_dispose.wav" });
    }
}
