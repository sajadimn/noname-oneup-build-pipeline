using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.Compilation;
using UnityEngine;

public static class WebBuildChecks
{
    private const string WebDefine = "UNITY_WEBGL";
    private const string AssetsFolder = "Assets/";

    private static readonly string[] OtherPlatformDefines = { "UNITY_EDITOR", "UNITY_ANDROID", "UNITY_IOS", "UNITY_IPHONE", "UNITY_STANDALONE" };

    public static List<BuildProblem> Find(WebBuildConfig config)
    {
        List<BuildProblem> problems = FindSceneProblems(config, File.Exists);
        problems.AddRange(FindCodeProblems(config));
        return problems;
    }

    public static List<BuildProblem> FindSceneProblems(WebBuildConfig config, System.Func<string, bool> exists)
    {
        List<BuildProblem> problems = new List<BuildProblem>();
        if (config.scenes == null || config.scenes.Length == 0)
        {
            problems.Add(new BuildProblem("The build config has no scenes.", true));
            return problems;
        }

        foreach (string scene in config.scenes.Where(x => !exists(x)))
            problems.Add(new BuildProblem("This scene does not exist: " + scene, true));

#if ONEUP_LOCALIZATION
        string first = BuildRules.AddStartScene(config.scenes, config.startScene, exists)[0];
        if (!string.IsNullOrEmpty(config.startScene) && Path.GetFileName(first) != Path.GetFileName(config.startScene))
            problems.Add(new BuildProblem("The web start scene is missing: " + config.startScene + ". Without it, texts and fonts can be empty on the web.", false));
#endif
        return problems;
    }

    private static IEnumerable<BuildProblem> FindCodeProblems(WebBuildConfig config)
    {
        foreach (Assembly assembly in CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies))
        {
            HashSet<string> defines = new HashSet<string>(assembly.defines.Where(x => !OtherPlatformDefines.Any(x.StartsWith))) { WebDefine };
            defines.UnionWith(config.extraScriptingDefines ?? new string[0]);
            foreach (string file in assembly.sourceFiles.Where(x => x.Replace('\\', '/').StartsWith(AssetsFolder)))
            {
                foreach (WebCodeProblem problem in WebCodeScanner.Find(File.ReadAllLines(file), defines))
                    yield return new BuildProblem($"{file}:{problem.Line} {problem.Text}", false);
            }
        }
    }
}
