using UnityEditor;
using UnityEditor.Build;

public class BuildPlayerSettingsBackup
{
    private string companyName;
    private string productName;
    private string androidIdentifier;
    private string iosIdentifier;
    private ScriptingImplementation androidBackend;
    private AndroidArchitecture androidArchitectures;
    private AndroidSdkVersions minSdkVersion;
    private AndroidSdkVersions targetSdkVersion;
    private bool useCustomKeystore;
    private WebGLCompressionFormat webCompression;
    private bool webDecompressionFallback;
    private string webTemplate;
    private ManagedStrippingLevel webStripping;
    private Il2CppCodeGeneration webCodeGeneration;
    private WebGLTextureSubtarget webTextures;
    private bool saved;

    public void Save()
    {
        companyName = PlayerSettings.companyName;
        productName = PlayerSettings.productName;
        androidIdentifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        iosIdentifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);
        androidBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
        androidArchitectures = PlayerSettings.Android.targetArchitectures;
        minSdkVersion = PlayerSettings.Android.minSdkVersion;
        targetSdkVersion = PlayerSettings.Android.targetSdkVersion;
        useCustomKeystore = PlayerSettings.Android.useCustomKeystore;
        webCompression = PlayerSettings.WebGL.compressionFormat;
        webDecompressionFallback = PlayerSettings.WebGL.decompressionFallback;
        webTemplate = PlayerSettings.WebGL.template;
        webStripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL);
        webCodeGeneration = PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.WebGL);
        webTextures = EditorUserBuildSettings.webGLBuildSubtarget;
        saved = true;
    }

    public void Restore()
    {
        if (!saved)
            return;

        PlayerSettings.companyName = companyName;
        PlayerSettings.productName = productName;
        RestoreIdentifier(NamedBuildTarget.Android, androidIdentifier);
        RestoreIdentifier(NamedBuildTarget.iOS, iosIdentifier);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, androidBackend);
        PlayerSettings.Android.targetArchitectures = androidArchitectures;
        PlayerSettings.Android.minSdkVersion = minSdkVersion;
        PlayerSettings.Android.targetSdkVersion = targetSdkVersion;
        PlayerSettings.Android.useCustomKeystore = useCustomKeystore;
        PlayerSettings.WebGL.compressionFormat = webCompression;
        PlayerSettings.WebGL.decompressionFallback = webDecompressionFallback;
        PlayerSettings.WebGL.template = webTemplate;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, webStripping);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, webCodeGeneration);
        EditorUserBuildSettings.webGLBuildSubtarget = webTextures;
        AssetDatabase.SaveAssets();
        saved = false;
    }

    private static void RestoreIdentifier(NamedBuildTarget target, string identifier)
    {
        if (PlayerSettings.GetApplicationIdentifier(target) != identifier)
            PlayerSettings.SetApplicationIdentifier(target, identifier);
    }
}
