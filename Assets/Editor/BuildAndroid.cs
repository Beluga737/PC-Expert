using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// CLI build entry points:
///   unity build "PC Expert" --target Android --execute-method BuildAndroid.PerformBuild -o Builds/PCExpert.apk
///   unity build "PC Expert" --target Android --execute-method BuildAndroid.PerformDevBuild -o Builds/PCExpert-dev.apk
/// PerformDevBuild compiles with the PC_EXPERT_DEV define (developer version with a large starting cash reserve).
/// </summary>
public static class BuildAndroid
{
    public const string NormalVersion = "0.6.0";
    public const int NormalCode = 6;
    public const string DevVersion = "0.6.0-dev";
    public const int DevCode = 60;
    private const string DevDefine = "PC_EXPERT_DEV";

    public static void PerformBuild() { Run(false); }

    public static void PerformDevBuild() { Run(true); }

    private static void Run(bool dev)
    {
        var nb = NamedBuildTarget.Android;
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.companyName = "Beluga";
        PlayerSettings.productName = "PC Expert";
        PlayerSettings.SetApplicationIdentifier(nb, "com.beluga.pcexpert");
        PlayerSettings.bundleVersion = dev ? DevVersion : NormalVersion;
        PlayerSettings.Android.bundleVersionCode = dev ? DevCode : NormalCode;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(nb, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        EditorUserBuildSettings.buildAppBundle = false;

        string prevDefines = PlayerSettings.GetScriptingDefineSymbols(nb);
        var tokens = new List<string>();
        if (!string.IsNullOrEmpty(prevDefines))
        {
            foreach (var token in prevDefines.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                if (token.Trim() != DevDefine) tokens.Add(token.Trim());
        }
        if (dev) tokens.Add(DevDefine);
        string newDefines = string.Join(";", tokens.ToArray());
        if (newDefines != prevDefines) PlayerSettings.SetScriptingDefineSymbols(nb, newDefines);
        AssetDatabase.SaveAssets();

        var args = Environment.GetCommandLineArgs();
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string defaultName = dev ? "PCExpert-dev.apk" : "PCExpert.apk";
        string output = Path.Combine(projectRoot, "Builds", defaultName);
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-buildOutput") output = args[i + 1];
        Directory.CreateDirectory(Path.GetDirectoryName(output));

        Debug.Log("[BuildAndroid] dev=" + dev + " backend=" + PlayerSettings.GetScriptingBackend(nb)
                  + " arch=" + PlayerSettings.Android.targetArchitectures + " id=" + PlayerSettings.GetApplicationIdentifier(nb)
                  + " version=" + PlayerSettings.bundleVersion + " code=" + PlayerSettings.Android.bundleVersionCode
                  + " defines=" + newDefines + " output=" + output);

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        bool ok = report.summary.result == BuildResult.Succeeded;
        Debug.Log("[BuildAndroid] result=" + report.summary.result + " dev=" + dev + " errors=" + report.summary.totalErrors
                  + " size=" + report.summary.totalSize + " output=" + output);
        if (!ok)
        {
            Debug.LogError("[BuildAndroid] build failed: " + report.summary.result);
            EditorApplication.Exit(1);
        }

        // Leave the editor configured for the regular player build after a dev build.
        if (dev)
        {
            if (prevDefines != newDefines) PlayerSettings.SetScriptingDefineSymbols(nb, prevDefines);
            PlayerSettings.bundleVersion = NormalVersion;
            PlayerSettings.Android.bundleVersionCode = NormalCode;
            AssetDatabase.SaveAssets();
        }
    }
}
