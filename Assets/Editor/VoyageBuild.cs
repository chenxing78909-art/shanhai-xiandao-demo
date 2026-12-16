// SPDX-License-Identifier: Apache-2.0
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
public static class VoyageBuild
{
    const string Scene = "Assets/Scenes/Voyage.unity";

    [MenuItem("Voyage/Build Windows")]
    public static void Windows()
    {
        CheckVoyage.Run();
        var report = BuildPipeline.BuildPlayer(new[] {Scene}, "Builds/Voyage.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Windows player build failed.");
    }
}
