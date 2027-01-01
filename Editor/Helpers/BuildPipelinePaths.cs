
public static class BuildPipelinePaths
{
    public const string Folder = "Assets/Settings/BuildPipeline";
    public const string MarketFolder = Folder + "/Market~";
    public const string BuildTypesConfig = Folder + "/BuildTypesConfig.asset";
    public const string AndroidBuildConfig = Folder + "/AndroidBuildConfig.asset";
    public const string IosBuildConfig = Folder + "/iOSBuildConfig.asset";
    public const string GitIgnoreContent = "!/Market~/\n!/Market~/**\n";
    public const string CommandLineScript = "Packages/noname-oneup-build-pipeline/Tools~/CommandLine/build.sh";
    public const string CommandLineUploadScript = "Packages/noname-oneup-build-pipeline/Tools~/CommandLine/upload.sh";
    public const string CommandLineFolder = "Tools/Build";
    public const string BundleSignerJar = "Packages/noname-oneup-build-pipeline/Tools~/BundleSigner/bundlesigner-0.1.13.jar";

    public static string Resolve(string path)
    {
        return BuildRules.ResolvePackagePath(path, name => UnityEditor.PackageManager.PackageInfo.FindForPackageName(name)?.resolvedPath);
    }
}
