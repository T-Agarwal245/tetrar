using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public sealed class IncludeHandTracker : BuildPlayerProcessor
{
    public override void PrepareForBuild(BuildPlayerContext context)
    {
        string path = Path.Combine(Application.dataPath, "../../hand-tracker/track_hands.py");
        context.AddAdditionalPathToStreamingAssets(Path.GetFullPath(path), "track_hands.py");

        // Release builds can supply a portable uv binary and its licenses.
        string directory = Environment.GetEnvironmentVariable("TETRAR_UV_DIR");
        if (string.IsNullOrEmpty(directory)) return;
        var target = context.BuildPlayerOptions.target;
        string executable = target == BuildTarget.StandaloneWindows64 ? "uv.exe" : "uv";
        foreach (string file in new[] { executable, "LICENSE-MIT", "LICENSE-APACHE" })
            context.AddAdditionalPathToStreamingAssets(Path.Combine(directory, file), file);
    }
}
