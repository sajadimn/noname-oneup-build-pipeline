using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WebBuildConfig))]
public class WebBuildConfigEditor : Editor
{
    private const int MaxShown = 15;

    private List<BuildProblem> problems;
    private string message;
    private bool isBusy;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        WebBuildConfig config = (WebBuildConfig)target;
        WebUploadDestination destination = WebUpload.GetDestination(config);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Uploads to", destination.UploadTo == "" ? "not set" : destination.UploadTo);

        using (new EditorGUI.DisabledScope(isBusy || EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Check"))
                problems = BuildChecks.Find(config);

            using (new EditorGUI.DisabledScope(destination.UploadTo == ""))
            {
                if (GUILayout.Button("Build And Upload") && Confirm(destination, "Build the game and put it online?"))
                    BuildAndUpload(config);
                string last = WebBuildFiles.FindLastBuild(config);
                using (new EditorGUI.DisabledScope(last == ""))
                {
                    if (GUILayout.Button("Upload The Last Build") && Confirm(destination, Path.GetFileName(last)))
                        Upload(config, last);
                }
            }
        }

        ShowResults();
    }

    private static bool Confirm(WebUploadDestination destination, string text)
    {
        return EditorUtility.DisplayDialog("Upload", $"{text}\n\n{destination.UploadTo}\n{destination.WebAddress}", "Upload", "Cancel");
    }

    private async void BuildAndUpload(WebBuildConfig config)
    {
        isBusy = true;
        BuildConfigData data = CommandLineBuildRules.CreateBuildData(config, PlayerSettings.bundleVersion,
            BuildNumberEditor.GetBuildNumber(config.buildTarget), CommandLineBuildRules.DefaultExportTaker, _ => "");
        BuildPipelineEditor.Init();
        bool success = await BuildPipelineEditor.Instance.Build(data);
        if (success)
            Upload(config, BuildPipelineEditor.Instance.LastBuildPath);
        else
            Finish("The build failed. See the Console.");
    }

    private async void Upload(WebBuildConfig config, string folder)
    {
        isBusy = true;
        message = "Uploading…";
        WebUploadResult result = await WebUpload.Run(config, folder);
        Finish(result.Message);
    }

    private void Finish(string text)
    {
        isBusy = false;
        message = text;
        if (this != null)
            Repaint();
    }

    private void ShowResults()
    {
        if (!string.IsNullOrEmpty(message))
            EditorGUILayout.HelpBox(message, MessageType.Info);
        if (problems == null)
            return;

        if (problems.Count == 0)
            EditorGUILayout.HelpBox("No problems found.", MessageType.Info);
        foreach (BuildProblem problem in problems.Take(MaxShown))
            EditorGUILayout.HelpBox(problem.Text, problem.StopsBuild ? MessageType.Error : MessageType.Warning);
        if (problems.Count > MaxShown)
            EditorGUILayout.LabelField($"and {problems.Count - MaxShown} more");
    }
}
