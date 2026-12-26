using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWindowsGame
{
    [MenuItem("Zombie Shooter/Build Windows Game")]
    public static void Build()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Windows", "VR Zombie Shooter.exe"));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception($"Windows build failed: {report.summary.result}");

        Debug.Log($"Windows game created at {path}, {report.summary.totalSize / 1024 / 1024} MB");
    }
}
