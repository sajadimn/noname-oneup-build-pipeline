using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class WebBuildConfig : BuildConfig
{
    [Header("Web")] public string template = "APPLICATION:Default";
    public WebGLCompressionFormat compression = WebGLCompressionFormat.Brotli;
    public bool decompressionFallback = true;
    public WebGLTextureSubtarget textures = WebGLTextureSubtarget.ASTC;
    public ManagedStrippingLevel stripping = ManagedStrippingLevel.Medium;
    public bool optimizeForSize = true;
    public string startScene = "Assets/Scenes/WebStart.unity";

    [Header("Web Textures")] public bool shrinkTextures = true;
    public int maxTextureSize = 1024;

    [Header("Web Paths")] [BuildPath(true)] public string buildPath = "Build";

    [Header("Web Files")] public List<string> removeFromBuild = new List<string>
    {
        "google-services*.json", "GoogleService-Info*.plist", "UnityServicesProjectConfiguration.json", "*.keystore", "*.jks", "*.p12", "*.pem"
    };

    [Header("Web Upload")] public string uploadTo = "";
    public string webAddress = "";
}
