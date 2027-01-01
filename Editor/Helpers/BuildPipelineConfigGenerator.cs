using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BuildPipelineConfigGenerator
{
    static BuildPipelineConfigGenerator()
    {
        EditorApplication.delayCall += Generate;
    }

    public static void Generate()
    {
        CreateFolder("Assets", "Settings");
        CreateFolder("Assets/Settings", "BuildPipeline");
        CreateGitIgnore(BuildPipelinePaths.Folder);
        BuildTypesConfig typesConfig = Create<BuildTypesConfig>(BuildPipelinePaths.BuildTypesConfig);
        Directory.CreateDirectory(BuildPipelinePaths.MarketFolder);
        if (NeedsStoreConfigs(typesConfig))
            CreateStoreConfigs(BuildPipelinePaths.Folder, typesConfig);
        ApplyBundleSignerJarToProject();
        CreateCommandLineScript(BuildPipelinePaths.CommandLineFolder);
    }

    [MenuItem("OneUp/Build/Copy Command Line Build Script", false, 21)]
    public static void CopyCommandLineScript()
    {
        CreateCommandLineScript(BuildPipelinePaths.CommandLineFolder);
    }

    public static bool CreateCommandLineScript(string folder)
    {
        bool created = CopyScript(BuildPipelinePaths.CommandLineScript, folder);
        return CopyScript(BuildPipelinePaths.CommandLineUploadScript, folder) || created;
    }

    private static bool CopyScript(string script, string folder)
    {
        string path = Path.Combine(folder, Path.GetFileName(script));
        if (File.Exists(path))
            return false;

        string source = BuildPipelinePaths.Resolve(script);
        if (!File.Exists(source))
            return false;

        Directory.CreateDirectory(folder);
        File.Copy(source, path);
        MakeExecutable(path);
        return true;
    }

    private static void MakeExecutable(string path)
    {
        if (Application.platform == RuntimePlatform.WindowsEditor)
            return;

        using System.Diagnostics.Process process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/bin/chmod", $"+x \"{path}\"") { UseShellExecute = false });
        process.WaitForExit();
    }

    public static bool CreateGitIgnore(string folder)
    {
        string path = Path.Combine(folder, ".gitignore");
        if (File.Exists(path))
            return false;

        File.WriteAllText(path, BuildPipelinePaths.GitIgnoreContent);
        return true;
    }

    public static bool ApplyBundleSignerJar(AndroidBuildConfig config)
    {
        if (config == null || !config.bundleSignerState)
            return false;

        if (!string.IsNullOrEmpty(config.bundleSignerJarFile) && !BuildRules.IsPackageCachePath(config.bundleSignerJarFile))
            return false;

        if (config.bundleSignerJarFile == BuildPipelinePaths.BundleSignerJar)
            return false;

        config.bundleSignerJarFile = BuildPipelinePaths.BundleSignerJar;
        return true;
    }

    public static void ApplyBundleSignerJarToProject()
    {
        bool changed = false;
        foreach (string guid in AssetDatabase.FindAssets("t:AndroidBuildConfig", new[] { BuildPipelinePaths.Folder }))
        {
            AndroidBuildConfig config = AssetDatabase.LoadAssetAtPath<AndroidBuildConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if (!ApplyBundleSignerJar(config))
                continue;

            EditorUtility.SetDirty(config);
            changed = true;
        }

        if (changed)
            AssetDatabase.SaveAssets();
    }

    public static bool NeedsStoreConfigs(BuildTypesConfig typesConfig)
    {
        return typesConfig.buildTypesConfig.Count == 0;
    }

    public static void CreateStoreConfigs(string folder, BuildTypesConfig typesConfig)
    {
        bool hadMultiBuild = typesConfig.multiBuildTypeConfig.Count > 0;
        foreach (BuildStoreConfig store in BuildStoreConfigs.All)
        {
            string path = $"{folder}/{store.name}.asset";
            BuildConfig config = AssetDatabase.LoadAssetAtPath<BuildConfig>(path);
            if (config == null)
            {
                config = store.IsIos ? CreateIos(store) : store.IsWeb ? CreateWeb(store) : CreateAndroid(store);
                AssetDatabase.CreateAsset(config, path);
            }

            BuildTypeConfig row = typesConfig.buildTypesConfig.FirstOrDefault(item => item.buildType == store.buildType);
            if (row == null)
                typesConfig.buildTypesConfig.Add(new BuildTypeConfig { buildType = store.buildType, buildConfig = config });
            else if (row.buildConfig == null)
                row.buildConfig = config;
        }

        if (!hadMultiBuild)
            typesConfig.multiBuildTypeConfig.AddRange(
                BuildStoreConfigs.MultiBuild.Select(buildType => new MultiBuildTypeConfig { buildType = buildType }));

        EditorUtility.SetDirty(typesConfig);
        AssetDatabase.SaveAssets();
    }

    private static AndroidBuildConfig CreateAndroid(BuildStoreConfig store)
    {
        AndroidBuildConfig config = ScriptableObject.CreateInstance<AndroidBuildConfig>();
        Apply(config, store, BuildTargetGroup.Android, BuildTarget.Android);
        config.minSdkVersion = BuildStoreConfigs.MinSdkVersion;
        config.targetSdkVersion = BuildStoreConfigs.TargetSdkVersion;
        config.scriptingImplementation = BuildStoreConfigs.AndroidScripting;
        config.targetArchitectures = BuildStoreConfigs.AndroidArchitectures;
        config.bundleSignerState = store.bundleSignerState;
        config.bundleSignerJarFile = "";
        ApplyBundleSignerJar(config);
        return config;
    }

    private static iOSBuildConfig CreateIos(BuildStoreConfig store)
    {
        iOSBuildConfig config = ScriptableObject.CreateInstance<iOSBuildConfig>();
        Apply(config, store, BuildTargetGroup.iOS, BuildTarget.iOS);
        config.targetMinimumIOSVersion = BuildStoreConfigs.MinimumIosVersion;
        config.compressionMethod = store.isDevelopVersion
            ? BuildStoreConfigs.IosDevelopCompression
            : BuildStoreConfigs.IosCompression;
        config.signingTeamId = "";
        return config;
    }

    private static WebBuildConfig CreateWeb(BuildStoreConfig store)
    {
        WebBuildConfig config = ScriptableObject.CreateInstance<WebBuildConfig>();
        Apply(config, store, BuildTargetGroup.WebGL, BuildTarget.WebGL);
        config.template = BuildStoreConfigs.BaleTemplate;
        return config;
    }

    private static void Apply(BuildConfig config, BuildStoreConfig store, BuildTargetGroup group, BuildTarget target)
    {
        config.name = store.name;
        config.buildTargetGroup = group;
        config.buildTarget = target;
        config.buildType = store.buildType;
        config.exportType = store.exportType;
        config.isDevelopVersion = store.isDevelopVersion;
        config.extraScriptingDefines = store.extraScriptingDefines.ToArray();
        config.scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
    }

    public static T Create<T>(string path) where T : ScriptableObject
    {
        T config = AssetDatabase.LoadAssetAtPath<T>(path);
        if (config != null)
            return config;

        config = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(config, path);
        AssetDatabase.SaveAssets();
        return config;
    }

    private static void CreateFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            AssetDatabase.CreateFolder(parent, name);
    }
}
