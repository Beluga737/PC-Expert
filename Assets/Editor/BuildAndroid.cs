using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>CLI build entry point: unity build "PC Expert" --target Android --execute-method BuildAndroid.PerformBuild -o Builds/PCExpert.apk</summary>
public static class BuildAndroid
{
    public static void PerformBuild()
    {
        var nb = NamedBuildTarget.Android;
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.companyName = "Beluga";
        PlayerSettings.productName = "PC Expert";
        PlayerSettings.SetApplicationIdentifier(nb, "com.beluga.pcexpert");
        PlayerSettings.bundleVersion = "0.5.0";
        PlayerSettings.Android.bundleVersionCode = 5;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetScriptingBackend(nb, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        EditorUserBuildSettings.buildAppBundle = false;
        AssetDatabase.SaveAssets();

        var args = Environment.GetCommandLineArgs();
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string output = Path.Combine(projectRoot, "Builds", "PCExpert.apk");
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-buildOutput") output = args[i + 1];
        Directory.CreateDirectory(Path.GetDirectoryName(output));

        Debug.Log("[BuildAndroid] backend=" + PlayerSettings.GetScriptingBackend(nb) + " arch=" + PlayerSettings.Android.targetArchitectures
                  + " id=" + PlayerSettings.GetApplicationIdentifier(nb) + " output=" + output);

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[BuildAndroid] result=" + report.summary.result + " errors=" + report.summary.totalErrors
                  + " size=" + report.summary.totalSize + " output=" + output);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("[BuildAndroid] build failed: " + report.summary.result);
            EditorApplication.Exit(1);
        }
    }
}
