using System.IO;
using UnityEditor.Build;
using UnityEngine;

public sealed class IncludeHandTracker : BuildPlayerProcessor
{
    public override void PrepareForBuild(BuildPlayerContext context)
    {
        string path = Path.Combine(Application.dataPath, "../../hand-tracker/track_hands.py");
        context.AddAdditionalPathToStreamingAssets(Path.GetFullPath(path), "track_hands.py");
    }
}
