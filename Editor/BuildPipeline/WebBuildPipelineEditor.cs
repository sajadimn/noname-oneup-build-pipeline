using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public class WebBuildPipelineEditor : ProjectBuildPipeline
{
    private const string ProjectTemplate = "PROJECT:";
    private const string TemplatesFolder = "Assets/WebGLTemplates/";

    private WebBuildConfig webBuildConfig;

    public override BuildPlayerOptions SetBuildOptions(BuildConfigData _buildConfigData)
    {
        buildOptions = new BuildPlayerOptions();
        webBuildConfig = _buildConfigData?.buildConfig as WebBuildConfig;
        if (webBuildConfig == null)
            return buildOptions;

        buildOptions.targetGroup = BuildTargetGroup.WebGL;
        buildOptions.options = _buildConfigData.developmentBuildState ? BuildOptions.Development : BuildOptions.None;
        base.SetBuildOptions(_buildConfigData);
        buildOptions.scenes = BuildRules.AddStartScene(webBuildConfig.scenes, webBuildConfig.startScene, File.Exists);
        return buildOptions;
    }

    protected override void SetPlayerSettings(BuildConfigData _buildConfigData)
    {
        PlayerSettings.WebGL.template = webBuildConfig.template;
        PlayerSettings.WebGL.compressionFormat = webBuildConfig.compression;
        PlayerSettings.WebGL.decompressionFallback = webBuildConfig.decompressionFallback;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, webBuildConfig.stripping);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL,
            webBuildConfig.optimizeForSize ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
        EditorUserBuildSettings.webGLBuildSubtarget = webBuildConfig.textures;
        base.SetPlayerSettings(_buildConfigData);
    }

    protected override void SetBuildConfigs(BuildConfigData _buildConfigData)
    {
        base.SetBuildConfigs(_buildConfigData);
        WebTextures.Shrink(webBuildConfig);
    }

    public override List<string> GetRequiredPaths(BuildConfigData _buildConfigData)
    {
        List<string> paths = base.GetRequiredPaths(_buildConfigData);
        if (_buildConfigData.buildConfig is WebBuildConfig config && config.template.StartsWith(ProjectTemplate))
            paths.Add(TemplatesFolder + config.template.Substring(ProjectTemplate.Length));
        return paths;
    }

    public override Task<bool> DoneBuildFile(BuildConfigData _buildConfigData, BuildPlayerOptions _buildOptions)
    {
        foreach (string file in WebBuildFiles.RemovePrivate(_buildOptions.locationPathName, webBuildConfig.removeFromBuild))
            Debug.Log("WebBuildPipelineEditor - Kept out of the web build: " + Path.GetFileName(file));
        WebBuildFiles.MarkAsNew(_buildOptions.locationPathName);
        return Task.FromResult(true);
    }

    protected override string GetPathName(BuildConfigData _buildConfigData)
    {
        string folder = string.IsNullOrEmpty(webBuildConfig.buildPath) ? "Build" : webBuildConfig.buildPath;
        return $"{folder}/{webBuildConfig.projectName}_{webBuildConfig.buildType}_V{_buildConfigData.version}_B{_buildConfigData.buildNumber}";
    }
}
