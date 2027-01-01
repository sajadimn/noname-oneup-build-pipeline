using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

public static class WebBuildFiles
{
    public const string Page = "index.html";
    public const string BuildFolder = "Build";
    public const string StreamingFolder = "StreamingAssets";

    private static readonly Regex BuildLink = new Regex("([\"'])" + BuildFolder + "/([^\"'?]+)(\\?v=[^\"']*)?\\1");
    private static readonly Regex StreamingLink = new Regex("(streamingAssetsUrl\\s*:\\s*[\"'])" + StreamingFolder + "(-[0-9a-f]{8})?([\"'])");
    private static readonly Regex StreamingCopy = new Regex("^" + StreamingFolder + "-[0-9a-f]{8}$");

    public static List<string> FindPrivate(string folder, IEnumerable<string> patterns)
    {
        return patterns.Where(x => !string.IsNullOrWhiteSpace(x))
            .SelectMany(x => Directory.GetFiles(folder, x.Trim(), SearchOption.AllDirectories))
            .Distinct().ToList();
    }

    public static List<string> RemovePrivate(string folder, IEnumerable<string> patterns)
    {
        List<string> files = FindPrivate(folder, patterns);
        foreach (string file in files)
            File.Delete(file);
        return files;
    }

    public static void MarkAsNew(string folder)
    {
        string page = Path.Combine(folder, Page);
        if (!File.Exists(page))
            return;

        string text = File.ReadAllText(page);
        string build = Path.Combine(folder, BuildFolder);
        if (Directory.Exists(build))
        {
            string version = GetHash(build);
            text = BuildLink.Replace(text, x => $"{x.Groups[1].Value}{BuildFolder}/{x.Groups[2].Value}?v={version}{x.Groups[1].Value}");
        }

        string streaming = Path.Combine(folder, StreamingFolder);
        if (Directory.Exists(streaming) && StreamingLink.IsMatch(text))
        {
            foreach (string old in GetStreamingCopies(folder))
                Directory.Delete(old, true);
            string name = $"{StreamingFolder}-{GetHash(streaming)}";
            Directory.Move(streaming, Path.Combine(folder, name));
            text = StreamingLink.Replace(text, x => x.Groups[1].Value + name + x.Groups[3].Value);
        }

        File.WriteAllText(page, text);
    }

    public static List<string> GetStreamingCopies(string folder)
    {
        return Directory.GetDirectories(folder).Where(x => StreamingCopy.IsMatch(Path.GetFileName(x))).ToList();
    }

    public static List<string> GetFiles(string folder)
    {
        string root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Where(x => Path.GetFileName(x) != ".DS_Store")
            .Select(x => x.Substring(root.Length).Replace('\\', '/'))
            .OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    public static string FindLastBuild(WebBuildConfig config)
    {
        string folder = string.IsNullOrEmpty(config.buildPath) ? "Build" : config.buildPath;
        if (!Directory.Exists(folder))
            return "";

        return Directory.GetDirectories(folder, $"{config.projectName}_{config.buildType}_*")
            .Where(x => File.Exists(Path.Combine(x, Page)))
            .OrderByDescending(x => File.GetLastWriteTimeUtc(Path.Combine(x, Page))).FirstOrDefault() ?? "";
    }

    private static string GetHash(string folder)
    {
        using MD5 md5 = MD5.Create();
        List<byte> all = new List<byte>();
        foreach (string file in GetFiles(folder))
        {
            all.AddRange(System.Text.Encoding.UTF8.GetBytes(file));
            all.AddRange(md5.ComputeHash(File.ReadAllBytes(Path.Combine(folder, file))));
        }

        return string.Concat(md5.ComputeHash(all.ToArray()).Take(4).Select(x => x.ToString("x2")));
    }
}
