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

    [Header("Web Paths")] [BuildPath(true)] public string buildPath = "Build";
}
