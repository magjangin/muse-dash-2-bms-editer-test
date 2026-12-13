using System;
using System.Collections.Generic;
using System.IO;

namespace bms_editer.Services;

public static partial class BmsParser
{
    private const int MaxMediaSearchDepth = 3;
    private const int MaxMediaSearchFiles = 100_000;

    private static Dictionary<string, string> BuildFileNameIndex(string directory)
    {
        var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(directory))
            return index;

        // 권한 없는 폴더(드라이브 맨 위의 System Volume Information 등) 하나 때문에 차트를 못 열면 안 된다.
        // 깊이와 개수도 막아 둔다. 드라이브 맨 위에 둔 차트를 열면 디스크 전체를 훑게 된다.
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            MaxRecursionDepth = MaxMediaSearchDepth,
            AttributesToSkip = 0,
        };

        var scanned = 0;
        try
        {
            foreach (var path in Directory.EnumerateFiles(directory, "*", options))
            {
                if (++scanned > MaxMediaSearchFiles)
                    break;

                var fileName = Path.GetFileName(path);
                var isTopLevel = string.Equals(Path.GetDirectoryName(path), directory, StringComparison.OrdinalIgnoreCase);
                if (!index.ContainsKey(fileName) || isTopLevel)
                    index[fileName] = path;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // 루트 폴더 접근 자체가 거부되어도 차트 파싱을 중단하지 않는다.
        }

        return index;
    }

    // guessed: 적힌 자리에 파일이 없어서 같은 이름을 하위 폴더에서 찾아 붙였는지.
    // 부르는 쪽이 이 결과를 저장 파일에 박지 않도록 구분해서 알려준다.
    private static string ResolveMediaPath(
        string baseDirectory, string mediaPath, Lazy<Dictionary<string, string>> fileNameIndex, out bool guessed)
    {
        guessed = false;
        if (string.IsNullOrWhiteSpace(mediaPath))
            return mediaPath;

        try
        {
            if (Path.IsPathRooted(mediaPath))
                return mediaPath;

            var directPath = Path.GetFullPath(Path.Combine(baseDirectory, mediaPath));
            if (File.Exists(directPath))
                return directPath;

            var fileName = Path.GetFileName(mediaPath);
            if (!string.IsNullOrEmpty(fileName) && fileNameIndex.Value.TryGetValue(fileName, out var indexedPath))
            {
                guessed = true;
                return indexedPath;
            }

            return directPath;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // 깨진 인코딩이나 불법 경로 문자 한 줄 때문에 차트 전체 열기가 실패하지 않도록 원문을 유지한다.
            return mediaPath;
        }
    }
}
