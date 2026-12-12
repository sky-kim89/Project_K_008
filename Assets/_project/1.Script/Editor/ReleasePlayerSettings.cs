// (Project_K_004 · Project_K_001 출시 기준 이식 — 2026-12-07. Steam · Play 게임즈 · TestMode 점검은 이 게임에 없어 뺐다)
// Product name, version and application identifiers live in GooglePlayBuild.

using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

public static class ReleasePlayerSettings
{
    public static void ApplyGooglePlay()
    {
        ApplyShared();

        NamedBuildTarget target = NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetApiCompatibilityLevel(target, ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Low);
        PlayerSettings.SetIl2CppCompilerConfiguration(target, Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSpeed);

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.Android.resizeableActivity = true;
        PlayerSettings.Android.renderOutsideSafeArea = false;
        PlayerSettings.Android.optimizedFramePacing = true;
        PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
        PlayerSettings.Android.blitType = AndroidBlitType.Auto;
        PlayerSettings.Android.minifyDebug = false;
        PlayerSettings.Android.minifyRelease = false;

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
            new[] { GraphicsDeviceType.OpenGLES3 });

        EditorUserBuildSettings.buildAppBundle = true;
        if (!string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            PlayerSettings.Android.useCustomKeystore = true;

        AssetDatabase.SaveAssets();
        Debug.Log("[Release Settings] Applied Google Play release defaults.");
    }

    public static void Validate()
    {
        int issues = 0;
        Need(PlayerSettings.Android.targetSdkVersion == AndroidSdkVersions.AndroidApiLevel36,
            "Android Target API must be 36.", ref issues);
        Need(PlayerSettings.Android.minSdkVersion == AndroidSdkVersions.AndroidApiLevel26,
            "Android Minimum API must be 26.", ref issues);
        Need(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64,
            "Android architecture must be ARM64 only.", ref issues);
        Need(EditorUserBuildSettings.buildAppBundle,
            "Android release output must be an App Bundle (AAB).", ref issues);
        Need(PlayerSettings.Android.useCustomKeystore &&
             !string.IsNullOrEmpty(PlayerSettings.Android.keystoreName),
            "Configure the private upload keystore (Keystore/ at the project root, never committed).", ref issues);
        Need(HasIcon(),
            "Assign the app icon (GooglePlayBuild.IconPath).", ref issues);
        Need(IsReleaseIdentifier(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)),
            "Finalize the Android package name (not the development or default identifier).", ref issues);
        Need(!PlayerSettings.productName.Contains("_", StringComparison.Ordinal),
            "Finalize the public product name without underscores.", ref issues);
        Need(PlayerSettings.bundleVersion != "0.0.1",
            "Replace the development bundle version before release.", ref issues);

        if (issues == 0)
            Debug.Log("[Release Settings] Google Play settings are ready.");
        else
            Debug.LogWarning($"[Release Settings] {issues} manual release item(s) remain.");
    }

    static void ApplyShared()
    {
        PlayerSettings.gcIncremental = true;
        PlayerSettings.usePlayerLog = true;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;
        PlayerSettings.runInBackground = false;

        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.allowDebugging = false;
        EditorUserBuildSettings.connectProfiler = false;
        EditorUserBuildSettings.buildWithDeepProfilingSupport = false;
    }

    static bool HasIcon()
    {
        foreach (Texture2D texture in PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any))
            if (texture != null) return true;
        foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        foreach (PlatformIcon icon in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind))
        foreach (Texture2D texture in icon.GetTextures())
            if (texture != null) return true;
        return false;
    }

    static bool IsReleaseIdentifier(string value)
        => value.IndexOf('.') > 0 &&
           value.IndexOf('_') < 0 &&
           value.IndexOf("defaultcompany", StringComparison.OrdinalIgnoreCase) < 0 &&
           value.IndexOf("Project_K", StringComparison.OrdinalIgnoreCase) < 0 &&
           value.IndexOf("Kim_Sky", StringComparison.OrdinalIgnoreCase) < 0;

    static void Need(bool condition, string message, ref int issues)
    {
        if (condition) return;
        issues++;
        Debug.LogWarning($"[Release Settings] {message}");
    }
}
