using System;
using UnityEditor;
using UnityEngine;

public static class CommandLineBuild
{
    public static async void Build()
    {
        int exitCode = 1;
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            string buildTypeName = CommandLineBuildRules.GetArgument(args, CommandLineBuildRules.BuildTypeArgument, CommandLineBuildRules.DefaultBuildType);
            string exportTaker = CommandLineBuildRules.GetArgument(args, CommandLineBuildRules.ExportTakerArgument, CommandLineBuildRules.DefaultExportTaker);

            BuildTypesConfig typesConfig = AssetDatabase.LoadAssetAtPath<BuildTypesConfig>(BuildPipelinePaths.BuildTypesConfig);
            BuildConfig buildConfig = CommandLineBuildRules.FindBuildConfig(typesConfig, buildTypeName, out string error);
            if (buildConfig == null)
            {
                Debug.LogError($"CommandLineBuild - {error}");
                return;
            }

            BuildConfigData data = CommandLineBuildRules.CreateBuildData(buildConfig, PlayerSettings.bundleVersion,
                BuildNumberEditor.GetBuildNumber(buildConfig.buildTarget), exportTaker, Environment.GetEnvironmentVariable);
            if (CommandLineBuildRules.MissingPasswords(data))
            {
                Debug.LogError("CommandLineBuild - Keystore passwords are missing");
                return;
            }

            bool isUpload = Environment.GetEnvironmentVariable(WebUpload.UploadVariable) == "1";
            if (isUpload && (!(buildConfig is WebBuildConfig web) || WebUpload.GetDestination(web).UploadTo == ""))
            {
                Debug.LogError("CommandLineBuild - Only a web build with a place to upload to can be uploaded");
                return;
            }

            Debug.Log($"CommandLineBuild - Building {buildTypeName} V{data.version} B{data.buildNumber}");
            BuildPipelineEditor.Init();
            bool success = await BuildPipelineEditor.Instance.Build(data);
            Debug.Log($"CommandLineBuild - Finished: {(success ? "success" : "failed")}");
            if (success && isUpload)
                success = (await WebUpload.Run((WebBuildConfig)buildConfig, BuildPipelineEditor.Instance.LastBuildPath)).Success;
            exitCode = success ? 0 : 1;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            EditorApplication.Exit(exitCode);
        }
    }
}
