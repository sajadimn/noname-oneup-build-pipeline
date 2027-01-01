using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public static class WebUpload
{
    public const string UploadVariable = "ONEUP_UPLOAD";

    public static Func<WebBuildConfig, WebUploadDestination> GetDefaultDestination;

    private const string NoJekyll = ".nojekyll";

    private static readonly string[] AllowedBesidePage = { ".git", ".gitignore", ".gitattributes", NoJekyll, ".DS_Store", "README.md", "LICENSE", "CNAME" };

    public static WebUploadDestination GetDestination(WebBuildConfig config)
    {
        if (!string.IsNullOrWhiteSpace(config.uploadTo))
            return new WebUploadDestination(config.uploadTo, config.webAddress);

        return GetDefaultDestination?.Invoke(config) ?? new WebUploadDestination("", "");
    }

    public static async Task<WebUploadResult> Run(WebBuildConfig config, string folder)
    {
        WebUploadDestination destination = GetDestination(config);
        List<string> privateFiles = config.removeFromBuild;
        string buildFolder = string.IsNullOrEmpty(folder) ? "" : Path.GetFullPath(folder);
        WebUploadResult result = await Task.Run(() => Upload(buildFolder, destination, privateFiles));
        if (result.Success)
            Debug.Log("WebUpload - " + result.Message);
        else
            Debug.LogError("WebUpload - Error: " + result.Message);
        return result;
    }

    public static WebUploadResult Upload(string folder, WebUploadDestination destination, IEnumerable<string> privateFiles)
    {
        if (string.IsNullOrEmpty(destination.UploadTo))
            return new WebUploadResult(false, "Enter where to upload first.");
        if (string.IsNullOrEmpty(folder) || !File.Exists(Path.Combine(folder, WebBuildFiles.Page)))
            return new WebUploadResult(false, "There is no web build to upload. Build first.");
        if (WebBuildFiles.FindPrivate(folder, privateFiles).Count > 0)
            return new WebUploadResult(false, "This build holds private files. Build again with this version of the package.");

        try
        {
            if (destination.IsGit)
                UploadToGit(folder, destination.UploadTo);
            else
                UploadToFolder(folder, destination.UploadTo);

            if (string.IsNullOrEmpty(destination.WebAddress))
                return new WebUploadResult(true, "Uploaded. Enter the web address to have it checked too.");

            string problem = WebUploadCheck.FindProblem(folder, destination.WebAddress);
            return problem == ""
                ? new WebUploadResult(true, "Online and checked: " + destination.WebAddress)
                : new WebUploadResult(false, "Uploaded, but " + problem);
        }
        catch (Exception exception)
        {
            return new WebUploadResult(false, exception.Message);
        }
    }

    private static void UploadToGit(string folder, string repository)
    {
        string copy = Path.Combine(Path.GetTempPath(), "oneup-web-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(copy);
        try
        {
            WebUploadCommand.Run("git", copy, "clone", "--quiet", "--depth", "1", "--", repository, ".");
            bool hasPage = File.Exists(Path.Combine(copy, WebBuildFiles.Page));
            if (!hasPage && Directory.GetFileSystemEntries(copy).Any(x => !AllowedBesidePage.Contains(Path.GetFileName(x))))
                throw new Exception("This repository holds something other than a web build. Use an empty one.");

            List<string> old = WebBuildFiles.GetStreamingCopies(copy);
            old.Add(Path.Combine(copy, WebBuildFiles.BuildFolder));
            old.Add(Path.Combine(copy, WebBuildFiles.StreamingFolder));
            foreach (string path in old.Where(Directory.Exists))
                Directory.Delete(path, true);

            foreach (string file in WebBuildFiles.GetFiles(folder))
            {
                string target = Path.Combine(copy, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(Path.Combine(folder, file), target, true);
            }

            File.WriteAllText(Path.Combine(copy, NoJekyll), "");
            WebUploadCommand.Run("git", copy, "add", "--all", "--force");
            if (WebUploadCommand.Run("git", copy, "status", "--porcelain") == "")
                return;

            WebUploadCommand.Run("git", copy, "commit", "--quiet", "-m", "Update the web build");
            WebUploadCommand.Run("git", copy, "push", "--quiet", "origin", "HEAD");
        }
        finally
        {
            DeleteCopy(copy);
        }
    }

    private static void UploadToFolder(string folder, string target)
    {
        string root = target.TrimEnd('/') + "/";
        WebUploadCommand.Run("chmod", folder, "-R", "a+rX", ".");
        WebUploadCommand.Run("rsync", folder, "-rtz", "--exclude=.DS_Store", "--exclude=/" + WebBuildFiles.Page, "./", root);
        WebUploadCommand.Run("rsync", folder, "-rtz", "./" + WebBuildFiles.Page, root);
    }

    private static void DeleteCopy(string copy)
    {
        foreach (string file in Directory.GetFiles(copy, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(copy, true);
    }
}
