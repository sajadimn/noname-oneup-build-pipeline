using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class BuildChecks
{
    private static readonly List<Func<BuildConfig, IEnumerable<BuildProblem>>> Checks = new List<Func<BuildConfig, IEnumerable<BuildProblem>>>();

    public static void Add(Func<BuildConfig, IEnumerable<BuildProblem>> check)
    {
        Checks.Add(check);
    }

    public static List<BuildProblem> Find(BuildConfig config)
    {
        List<BuildProblem> problems = new List<BuildProblem>();
        if (config is WebBuildConfig webConfig)
            problems.AddRange(WebBuildChecks.Find(webConfig));
        foreach (Func<BuildConfig, IEnumerable<BuildProblem>> check in Checks)
            problems.AddRange(check(config));
        return problems.OrderByDescending(x => x.StopsBuild).ToList();
    }

    public static bool CanBuild(BuildConfig config)
    {
        List<BuildProblem> problems = Find(config);
        foreach (BuildProblem problem in problems)
        {
            if (problem.StopsBuild)
                Debug.LogError("BuildChecks - Error: " + problem.Text);
            else
                Debug.LogWarning("BuildChecks - " + problem.Text);
        }

        return !problems.Exists(x => x.StopsBuild);
    }
}
