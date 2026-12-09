using System;

public static class CommandLineBuildRules
{
    public const string BuildTypeArgument = "-oneupBuildType";
    public const string ExportTakerArgument = "-oneupExportTaker";
    public const string DefaultBuildType = "Dev_MyKet";
    public const string DefaultExportTaker = "CLI";
    public const string KeystorePassVariable = "ONEUP_KEYSTORE_PASS";
    public const string KeyaliasPassVariable = "ONEUP_KEYALIAS_PASS";

    public static string GetArgument(string[] args, string name, string fallback)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name)
                return args[i + 1];
        }

        return fallback;
    }

    public static BuildConfig FindBuildConfig(BuildTypesConfig typesConfig, string buildTypeName, out string error)
    {
        if (typesConfig == null)
        {
            error = $"No build types config at {BuildPipelinePaths.BuildTypesConfig}";
            return null;
        }

        if (!Enum.TryParse(buildTypeName, out BuildTypes buildType) || !Enum.IsDefined(typeof(BuildTypes), buildType) || int.TryParse(buildTypeName, out _))
        {
            error = $"Unknown build type: {buildTypeName}";
            return null;
        }

        BuildTypeConfig typeConfig = typesConfig.buildTypesConfig.Find(x => x.buildType == buildType);
        if (typeConfig == null || typeConfig.buildConfig == null)
        {
            error = $"No build config for {buildTypeName} in {BuildPipelinePaths.BuildTypesConfig}";
            return null;
        }

        error = "";
        return typeConfig.buildConfig;
    }

    public static BuildConfigData CreateBuildData(BuildConfig config, string version, int currentBuildNumber, string exportTaker, Func<string, string> environment)
    {
        BuildConfigData data = new BuildConfigData
        {
            buildConfig = config,
            developmentBuildState = false,
            personalAddressableName = "",
            version = version,
            buildNumber = currentBuildNumber + 1,
            exportTaker = exportTaker
        };

        if (NeedsPasswords(config))
        {
            data.keystorePass = environment(KeystorePassVariable);
            data.keyaliasPass = environment(KeyaliasPassVariable);
        }

        return data;
    }

    public static bool MissingPasswords(BuildConfigData data)
    {
        if (!NeedsPasswords(data.buildConfig))
            return false;

        return string.IsNullOrEmpty(data.keystorePass) || string.IsNullOrEmpty(data.keyaliasPass);
    }

    private static bool NeedsPasswords(BuildConfig config)
    {
        return BuildRules.NeedsKeystorePasswords(new[] { config });
    }
}
