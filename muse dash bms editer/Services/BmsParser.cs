using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using bms_editer.Models;

namespace bms_editer.Services;

// 파일 하나를 읽어낸 결과. BPM 과 마디 수는 Chart 안에 들어 있다.
// 키음 목록만 따로 나오는데, 정의된 순서를 그대로 지켜야 해서
// 순서가 없는 Chart.WavTable 로는 대신할 수 없기 때문이다.
//
// Encoding 은 이 파일을 어떤 인코딩으로 읽어냈는지다. 저장할 때 같은 인코딩으로
// 되돌려 써야 원본이 갈아치워지지 않는다.
public sealed record BmsParseResult(BmsChart Chart, IReadOnlyList<BmsWavItem> WavItems, Encoding Encoding)
{
    public double Bpm => Chart.Header.Bpm;
    public int MeasureCount => Chart.MeasureCount;
}

public static partial class BmsParser
{
    [GeneratedRegex(@"^#WAV([0-9a-zA-Z]{2,3})\s+(.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WavRegex();

    [GeneratedRegex(@"^#TITLE\s+(.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TitleRegex();

    [GeneratedRegex(@"^#ARTIST\s+(.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ArtistRegex();

    [GeneratedRegex(@"^#BPM\s+([0-9\.]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BpmRegex();

    // #BPMxx 확장 BPM 표. "#BPM " 과 달리 번호가 붙으므로 위 정규식과 겹치지 않는다.
    // 이 줄은 원문 보존 대상으로도 남는다(IsConsumedHeader 에 넣지 않는다).
    // 읽어두는 이유는 저장이 아니라 채널 08 의 BPM 변화를 풀어내기 위해서다.
    [GeneratedRegex(@"^#BPM([0-9a-zA-Z]{2})\s+([0-9\.]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExtendedBpmRegex();

    [GeneratedRegex(@"^#GENRE\s+(.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GenreRegex();

    // #PLAYLEVEL 과 겹치지 않는다. "#PLAYER" 뒤에는 반드시 공백이 와야 한다.
    [GeneratedRegex(@"^#PLAYER\s+([0-9]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PlayerRegex();

    [GeneratedRegex(@"^#RANK\s+([0-9]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RankRegex();

    [GeneratedRegex(@"^#PLAYLEVEL\s+(.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PlayLevelRegex();

    [GeneratedRegex(@"^#BMSEDITER_OFFSET\s+([-+0-9\.]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AudioOffsetRegex();

    // 마디는 보통 세 자리지만, 규격을 넘겨 네 자리를 쓰는 차트가 실제로 있다.
    // 세 자리로만 받으면 해석에 실패해서 "에디터가 모르는 줄"이 되고,
    // 저장할 때 데이터 줄이 아니라 파일 맨 위 헤더 블록으로 끌려 올라갔다.
    [GeneratedRegex(@"^#([0-9]{3,})([0-9a-zA-Z]{2}):(.*)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DataRegex();

    // 갈래를 나누는 제어 줄. 어느 갈래가 뽑힐지는 해석하지 않고, 줄마다 어느 갈래 안에 있는지(BranchId)만 적는다.
    [GeneratedRegex(
        @"^#(?:RANDOM|SETRANDOM|ENDRANDOM|RONDAM|IF|ELSEIF|ELSE|ENDIF|SWITCH|SETSWITCH|CASE|SKIP|DEF|ENDSW)(?:\s|$)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ControlFlowRegex();

    public const int MaxMeasureNumber = 9999;

    private static readonly HashSet<string> SupportedChannels = new(StringComparer.OrdinalIgnoreCase)
    {
        "16", "11", "12", "13", "14", "15", "18"
    };

    // 예전에는 반환값 하나에 out 3개였다. 그중 BPM 과 마디 수는 차트 안에도 같은 값이
    // 들어 있어서, 호출한 쪽이 어느 쪽을 믿어야 하는지 매번 헷갈렸다.
    // 이제 차트를 다 채워서 하나로 돌려준다.
    // baseDirectory: 키음 상대 경로의 기준 폴더. 자동 저장본처럼 원본 폴더 밖에 있는 파일을 읽을 때 넘긴다.
    public static BmsParseResult Parse(string filePath, string? baseDirectory = null)
    {
        if (!File.Exists(filePath))
        {
            var empty = new BmsChart();
            empty.Header.Bpm = 120.0;
            empty.MeasureCount = 32;
            return new BmsParseResult(empty, new List<BmsWavItem>(), DefaultEncoding);
        }

        // 적힌 경로에 파일이 없을 때만 만든다. 대부분의 차트는 적힌 그대로라 폴더를 훑을 일이 없다.
        // 파일을 바이트로 한 번만 읽고 인코딩을 가려낸다. 어느 인코딩으로 읽었는지는
        // 결과에 실어 보내, 저장할 때 그대로 되돌려 쓴다.
        var (rawLines, encoding, newLine, directory, mediaPathIndex) = ReadLinesWithMetadata(filePath, baseDirectory);
        return ParseLines(rawLines, encoding, directory, mediaPathIndex, newLine);
    }

    internal static (string[] Lines, Encoding Encoding, string NewLine, string Directory, Lazy<Dictionary<string, string>> MediaPathIndex) ReadLinesWithMetadata(
        string filePath, string? baseDirectory = null)
    {
        var directory = baseDirectory ?? Path.GetDirectoryName(filePath) ?? "";
        var mediaPathIndex = new Lazy<Dictionary<string, string>>(() => BuildFileNameIndex(directory));
        var (lines, encoding, newLine) = ReadAllLines(filePath, directory, mediaPathIndex);
        return (lines, encoding, newLine, directory, mediaPathIndex);
    }

    internal static BmsParseResult ParseLines(
        string[] rawLines,
        Encoding encoding,
        string directory,
        Lazy<Dictionary<string, string>>? mediaPathIndex = null,
        string newLine = "\r\n")
    {
        var chart = new BmsChart { NewLine = newLine };
        var parsedBpm = 120.0;
        var wavItems = new List<BmsWavItem>();
        mediaPathIndex ??= new Lazy<Dictionary<string, string>>(() => BuildFileNameIndex(directory));

        var maxMeasure = 0;
        var has3DigitWav = false;

        // 1단계: WAV 정의 및 기본 메타데이터 수집
        foreach (var rawLine in rawLines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || !line.StartsWith('#')) continue;

            // 데이터 줄(#00111:...)은 2단계 몫이다. 헤더 정규식 열 개를 줄마다 헛돌리지 않는다.
            if (line.Length > 1 && char.IsAsciiDigit(line[1])) continue;

            var titleMatch = TitleRegex().Match(line);
            if (titleMatch.Success)
            {
                chart.Header.Title = titleMatch.Groups[1].Value.Trim();
                continue;
            }

            var artistMatch = ArtistRegex().Match(line);
            if (artistMatch.Success)
            {
                chart.Header.Artist = artistMatch.Groups[1].Value.Trim();
                continue;
            }

            var bpmMatch = BpmRegex().Match(line);
            if (bpmMatch.Success)
            {
                if (double.TryParse(bpmMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var tempBpm)
                    && double.IsFinite(tempBpm) && tempBpm > 0)
                {
                    parsedBpm = tempBpm;
                }
                continue;
            }

            var extendedBpmMatch = ExtendedBpmRegex().Match(line);
            if (extendedBpmMatch.Success)
            {
                if (double.TryParse(extendedBpmMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var tableBpm)
                    && double.IsFinite(tableBpm) && tableBpm > 0)
                {
                    chart.BpmTable[extendedBpmMatch.Groups[1].Value.ToUpperInvariant()] = tableBpm;
                }
                continue;
            }

            var genreMatch = GenreRegex().Match(line);
            if (genreMatch.Success)
            {
                chart.Header.Genre = genreMatch.Groups[1].Value.Trim();
                continue;
            }

            // #PLAYER 는 1(Single)/2(Couple)/3(Double). 파일 값을 그대로 담아둔다.
            var playerMatch = PlayerRegex().Match(line);
            if (playerMatch.Success)
            {
                if (int.TryParse(playerMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var tempPlayer))
                    chart.Header.Player = tempPlayer;
                continue;
            }

            var rankMatch = RankRegex().Match(line);
            if (rankMatch.Success)
            {
                if (int.TryParse(rankMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var tempRank))
                    chart.Header.Rank = tempRank;
                continue;
            }

            var playLevelMatch = PlayLevelRegex().Match(line);
            if (playLevelMatch.Success)
            {
                chart.Header.Level = playLevelMatch.Groups[1].Value.Trim();
                continue;
            }

            var audioOffsetMatch = AudioOffsetRegex().Match(line);
            if (audioOffsetMatch.Success)
            {
                if (double.TryParse(audioOffsetMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var tempOffset)
                    && double.IsFinite(tempOffset))
                    chart.Header.AudioOffsetMs = tempOffset;
                continue;
            }

            var wavMatch = WavRegex().Match(line);
            if (wavMatch.Success)
            {
                var key = wavMatch.Groups[1].Value.ToUpperInvariant();
                var wavFile = wavMatch.Groups[2].Value.Trim();

                if (key.Length == 3)
                {
                    has3DigitWav = true;
                }

                var absoluteWavPath = ResolveMediaPath(directory, wavFile, mediaPathIndex, out var pathGuessed);
                chart.WavTable[key] = absoluteWavPath;

                wavItems.Add(new BmsWavItem
                {
                    Key = key,
                    FilePath = absoluteWavPath,
                    SourceText = wavFile,
                    IsPathGuessed = pathGuessed,
                });
            }
        }

        // 2단계: 채보 데이터(노트) 및 제어문 파싱
        var currentMeasure = 0;
        var currentBranchId = 0;
        var branches = new BranchTracker();

        for (var lineIndex = 0; lineIndex < rawLines.Length; lineIndex++)
        {
            var rawLine = rawLines[lineIndex];
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            // '#' 로 시작하지 않는 줄은 주석이다(`*----` 같은 구분선이 흔하다).
            // 예전에는 원문 보존 대상에서 빠져 저장할 때 통째로 사라졌다.
            // 조건 블록(#IF~#ENDIF) 안의 주석은 현재 마디·갈래에 붙여 블록 밖으로 탈출하지 않게 한다.
            if (!line.StartsWith('#'))
            {
                chart.PreservedLines.Add(new BmsRawLine
                {
                    Text = line,
                    Measure = currentBranchId > 0 ? currentMeasure : -1,
                    Order = lineIndex,
                    BranchId = currentBranchId,
                });
                continue;
            }

            var dataMatch = DataRegex().Match(line);

            // 숫자가 int 범위나 허용 마디 상한(9999)을 넘는 마디 번호. 줄 하나 때문에 파일 전체를 못 여는 일이 없게 보존줄로 넘긴다.
            var measureNum = 0;
            if (!dataMatch.Success || !int.TryParse(dataMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out measureNum) || measureNum > MaxMeasureNumber)
            {
                // 갈래를 나누는 제어 줄
                if (ControlFlowRegex().IsMatch(line))
                {
                    chart.HasConditionalBlocks = true;
                    currentBranchId = branches.Apply(ControlKeyword(line));

                    chart.PreservedLines.Add(new BmsRawLine
                    {
                        Text = line,
                        Measure = currentMeasure,
                        Order = lineIndex,
                        BranchId = currentBranchId,
                        IsControlFlow = true,
                    });
                    continue;
                }

                // 데이터 줄도 아니고 1단계에서 읽어간 헤더도 아니면 에디터가 모르는 줄이다.
                // 저장할 때 그대로 되돌려 놓으려고 원문을 보관한다.
                // 조건 블록 안의 확장 태그는 해당 갈래 자리에 남긴다.
                if (!IsConsumedHeader(line))
                {
                    chart.PreservedLines.Add(new BmsRawLine
                    {
                        Text = line,
                        Measure = currentBranchId > 0 ? currentMeasure : -1,
                        Order = lineIndex,
                        BranchId = currentBranchId,
                    });
                }
                continue;
            }

            var channel = dataMatch.Groups[2].Value; // 예: "11", "12" ...
            var dataStr = dataMatch.Groups[3].Value.Trim();
            currentMeasure = measureNum;

            // 편집 대상은 1P 건반 채널(16-11-12-13-14-15-18)뿐이다.
            // 나머지(BGM·마디 길이·BPM 변화·STOP·BGA·롱노트·2P 등)는 원문 그대로 보관한다.
            if (!SupportedChannels.Contains(channel))
            {
                chart.PreservedLines.Add(new BmsRawLine
                {
                    Text = line,
                    Measure = measureNum,
                    Order = lineIndex,
                    BranchId = currentBranchId,
                });

                // 건반이 없는 뒷마디까지 그리드가 이어지도록 마디 수에도 반영한다.
                maxMeasure = Math.Max(maxMeasure, measureNum);

                // 편집 대상은 아니지만 격자·재생 시각을 맞추려면 읽어는 둬야 하는 채널들.
                // 원문 보존은 위에서 이미 했으므로 저장에는 영향이 없다.
                ReadTimingChannel(chart, measureNum, channel, dataStr);
                continue;
            }

            maxMeasure = Math.Max(maxMeasure, measureNum);

            // 데이터 자르기 단위 크기 결정 (2자리 또는 3자리)
            var chunkSize = DetermineChunkSize(dataStr, has3DigitWav, chart.WavTable);

            // 끝에 남는 자투리(칸 하나가 못 되는 글자)는 버린다. 칸 수는 꽉 찬 칸만 센다.
            //
            // 예전에는 칸마다 문자열을 잘라 목록에 담은 뒤 빈 칸("00")을 걸렀다. 데이터 줄은 대부분
            // 빈 칸이라, 큰 차트를 열 때 버릴 문자열만 수십만 개 만들었다. 이제 노트가 있는 칸만 자른다.
            var totalChunks = dataStr.Length / chunkSize;
            for (var index = 0; index < totalChunks; index++)
            {
                var slot = dataStr.AsSpan(index * chunkSize, chunkSize);

                // 빈 데이터("00", "000") 건너뛰기
                if (!slot.ContainsAnyExcept('0')) continue;

                var code = new string(slot).ToUpperInvariant();
                var position = (double)index / totalChunks;
                chart.Notes.Add(new BmsNote
                {
                    Measure = measureNum,
                    LaneId = channel,
                    Position = position,
                    WavKey = code,
                    Type = NoteType.Normal,
                    BranchId = currentBranchId,
                    SourceLineOrder = lineIndex,
                });
            }
        }

        var measureCount = Math.Max(32, maxMeasure + 1);
        chart.Header.Bpm = parsedBpm;
        chart.MeasureCount = measureCount;
        return new BmsParseResult(chart, wavItems, encoding);
    }

    // 1단계에서 이미 읽어간(= 저장할 때 에디터가 새로 써주는) 헤더인지 판별한다.
    // 여기서 false 인 줄만 원문 보관 대상이 된다.
    private static bool IsConsumedHeader(string line) =>
        TitleRegex().IsMatch(line)
        || ArtistRegex().IsMatch(line)
        || BpmRegex().IsMatch(line)
        || GenreRegex().IsMatch(line)
        || PlayerRegex().IsMatch(line)
        || RankRegex().IsMatch(line)
        || PlayLevelRegex().IsMatch(line)
        || AudioOffsetRegex().IsMatch(line)
        || WavRegex().IsMatch(line);

    // 시간축을 바꾸는 채널을 읽어 차트에 담는다.
    //
    // 이 줄들은 예전에도 원문 그대로 보존돼서 저장하면 되돌아왔다. 문제는 **읽는 쪽**이었다.
    // 아무도 해석하지 않아서 격자·노트 위치·키음 타이밍이 전부 단일 BPM 과 4/4 를 가정했고,
    // 박자나 BPM 이 바뀌는 차트는 그 지점 이후로 화면과 소리가 어긋났다.
    private static void ReadTimingChannel(BmsChart chart, int measure, string channel, string data)
    {
        // 02: 마디 길이 배율. 슬롯이 아니라 실수 하나가 통째로 온다. (#00002:0.75)
        if (string.Equals(channel, "02", StringComparison.OrdinalIgnoreCase))
        {
            if (double.TryParse(data, NumberStyles.Float, CultureInfo.InvariantCulture, out var length)
                && double.IsFinite(length) && length > 0)
                chart.MeasureLengths[measure] = length;
            return;
        }

        // 03: 16진수 두 자리를 그대로 BPM 으로 쓴다. 정수만 되고 255가 한계다.
        if (string.Equals(channel, "03", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var (position, code) in EnumerateSlots(data))
            {
                if (int.TryParse(code, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var bpm) && bpm > 0)
                    chart.BpmChanges.Add(new BpmChange(measure, position, bpm));
            }
            return;
        }

        // 08: base-36 번호로 #BPMxx 표를 가리킨다. 소수점도 되고 255도 넘는다.
        if (string.Equals(channel, "08", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var (position, code) in EnumerateSlots(data))
            {
                if (chart.BpmTable.TryGetValue(code, out var bpm) && bpm > 0)
                    chart.BpmChanges.Add(new BpmChange(measure, position, bpm));
            }
        }
    }

    // 데이터 줄을 두 자리씩 끊어 "마디 안 위치 + 코드"로 내놓는다. 빈 칸("00")은 건너뛴다.
    private static IEnumerable<(double Position, string Code)> EnumerateSlots(string data)
    {
        var count = data.Length / 2;
        if (count == 0)
            yield break;

        for (var i = 0; i < count; i++)
        {
            var code = data.Substring(i * 2, 2).ToUpperInvariant();
            if (code == "00")
                continue;

            yield return ((double)i / count, code);
        }
    }

    internal static int DetermineChunkSize(string dataStr, bool has3DigitWav, Dictionary<string, string> wavTable)
    {
        if (!has3DigitWav)
            return 2;

        if (dataStr.Length % 3 == 0 && dataStr.Length % 2 != 0)
            return 3;

        if (dataStr.Length % 6 == 0)
        {
            var matchCount2 = 0;
            var matchCount3 = 0;

            for (var i = 0; i < dataStr.Length; i += 2)
            {
                var k = dataStr.Substring(i, 2).ToUpperInvariant();
                if (k != "00" && wavTable.ContainsKey(k))
                    matchCount2++;
            }

            for (var i = 0; i < dataStr.Length; i += 3)
            {
                var k = dataStr.Substring(i, 3).ToUpperInvariant();
                if (k != "000" && wavTable.ContainsKey(k))
                    matchCount3++;
            }

            if (matchCount3 > matchCount2)
            {
                return 3;
            }
        }

        return 2;
    }
}
