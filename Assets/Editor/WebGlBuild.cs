using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class WebGlBuild
{
    private const string Scene = "Assets/Scenes/Main.unity";
    private const string Destination = "Build/WebGL";

    [MenuItem("Lucky Reels/Build WebGL")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            throw new InvalidOperationException("Install WebGL Build Support in Unity Hub first.");

        Directory.CreateDirectory(Destination);
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = Destination,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("WebGL export failed: " + report.summary.result);
    }
}
