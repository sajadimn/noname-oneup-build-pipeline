public class WebUploadDestination
{
    public WebUploadDestination(string uploadTo, string webAddress)
    {
        UploadTo = (uploadTo ?? "").Trim();
        WebAddress = (webAddress ?? "").Trim();
    }

    public string UploadTo { get; }
    public string WebAddress { get; }
    public bool IsGit => UploadTo.EndsWith(".git") || UploadTo.StartsWith("https://") || UploadTo.StartsWith("git@");
}
