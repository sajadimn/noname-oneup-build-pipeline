using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;

public static class WebUploadCheck
{
    private const int WaitSeconds = 300;
    private const int SecondsBetweenTries = 5;
    private const int TimeoutMilliseconds = 60000;
    private const int FileTries = 3;

    public static string FindProblem(string folder, string webAddress)
    {
        string address = webAddress.TrimEnd('/') + "/";
        byte[] page = File.ReadAllBytes(Path.Combine(folder, WebBuildFiles.Page));
        DateTime end = DateTime.UtcNow.AddSeconds(WaitSeconds);
        string frameOptions = "";
        string error = "";
        while (true)
        {
            byte[] online = Download(address + "?check=" + Guid.NewGuid().ToString("N"), out frameOptions, out error);
            if (online != null && online.SequenceEqual(page))
                break;
            if (DateTime.UtcNow > end)
                return $"the new page is not at {address} after {WaitSeconds / 60} minutes. {error}".Trim();

            Thread.Sleep(SecondsBetweenTries * 1000);
        }

        if (!string.IsNullOrEmpty(frameOptions))
            return $"the host sends X-Frame-Options ({frameOptions}), so the game can't open inside another page such as Bale for web.";

        string text = Encoding.UTF8.GetString(page);
        foreach (string file in WebBuildFiles.GetFiles(folder).Where(x => x != WebBuildFiles.Page))
        {
            byte[] expected = File.ReadAllBytes(Path.Combine(folder, file));
            if (!IsOnline(address + GetLink(file, text), expected, out error))
                return $"this file is missing or different online: {file}. {error}".Trim();
        }

        return "";
    }

    public static string GetLink(string file, string page)
    {
        string link = string.Join("/", file.Split('/').Select(Uri.EscapeDataString));
        int start = page.IndexOf(file + "?v=", StringComparison.Ordinal);
        if (start < 0)
            return link;

        int version = start + file.Length;
        return link + page.Substring(version, page.IndexOfAny(new[] { '"', '\'' }, version) - version);
    }

    private static bool IsOnline(string address, byte[] expected, out string error)
    {
        error = "";
        for (int i = 0; i < FileTries; i++)
        {
            byte[] online = Download(address, out _, out error);
            if (online != null && online.SequenceEqual(expected))
                return true;

            Thread.Sleep(SecondsBetweenTries * 1000);
        }

        return false;
    }

    private static byte[] Download(string address, out string frameOptions, out string error)
    {
        frameOptions = "";
        error = "";
        try
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(address);
            request.Timeout = TimeoutMilliseconds;
            request.ReadWriteTimeout = TimeoutMilliseconds;
            request.Headers[HttpRequestHeader.CacheControl] = "no-cache";
            using WebResponse response = request.GetResponse();
            frameOptions = response.Headers["X-Frame-Options"];
            using Stream stream = response.GetResponseStream();
            using MemoryStream memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return null;
        }
    }
}
