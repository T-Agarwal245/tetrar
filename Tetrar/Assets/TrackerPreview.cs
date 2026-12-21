using System;
using System.IO;
using UnityEngine;

[RequireComponent(typeof(HandTracking))]
public sealed class TrackerPreview : MonoBehaviour
{
    public static bool AutoStart { get; set; } = true;
    private HandTracking tracking;
    private TrackerProcess tracker;
    private Texture2D preview;
    private string problem;
    private bool bundledTracker;
    private float lastFrame;
    private GUIStyle text;
    private GUIStyle toggle;

    private void OnEnable()
    {
        tracking = GetComponent<HandTracking>();
        StartCamera();
    }

    private void StartCamera()
    {
        problem = null;
        if (!tracking.udpReciever.Listening)
        {
            problem = "Close other Tetrar instances and restart.";
            return;
        }
        string script = Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../hand-tracker/track_hands.py"))
            : Path.Combine(Application.streamingAssetsPath, "track_hands.py");
        try
        {
            tracker = new TrackerProcess(script, tracking.udpReciever.port);
            bundledTracker = TrackerProcess.IsBundled(script);
        }
        catch (Exception error)
        {
            problem = error is FileNotFoundException ? "Tracker script missing."
                : TrackerProcess.IsBundled(script) ? "Could not start the tracker. Extract the whole download again."
                : "Could not start uv. Check installation.";
            Debug.LogWarning($"Hand tracker startup failed. {error.Message}");
        }
    }

    private void StopCamera()
    {
        tracker?.Dispose();
        tracker = null;
        if (preview) Destroy(preview);
        preview = null;
    }

    private void OnDisable() => StopCamera();

    private void Toggle()
    {
        if (tracker == null) StartCamera();
        else StopCamera();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.C)) Toggle();
        if (tracker == null) return;
        if (tracker.Exited)
        {
            problem = tracker.OpeningCamera
                ? "Check camera access and close other camera apps."
                : bundledTracker ? "The tracker stopped. Extract the whole download again."
                : "Check uv, Python 3.12 and the tracker dependencies.";
            Debug.LogWarning($"Hand tracker stopped. {tracker.LastError}");
            StopCamera();
            return;
        }

        string frame = tracker.TakeFrame();
        if (frame == null) return;
        if (!preview) preview = new Texture2D(2, 2, TextureFormat.RGB24, false);
        try
        {
            if (preview.LoadImage(Convert.FromBase64String(frame))) lastFrame = Time.unscaledTime;
        }
        catch (FormatException) { /* Wait for a complete frame. */ }
    }

    private void OnGUI()
    {
        float scale = Mathf.Max(0.65f, Mathf.Min(Screen.width / 1280f, Screen.height / 800f));
        float margin = 16 * scale;
        float width = 294 * scale;
        float bar = 36 * scale;
        bool live = preview && Time.unscaledTime - lastFrame < 1.5f;
        string status = "Camera off";
        string hint = problem;
        if (tracker != null)
        {
            if (live)
                status = tracking.Holding ? "Holding block" : tracking.Pinching ? "Pinching"
                    : tracking.Tracking ? "Tracking hand" : "Show one hand";
            else
            {
                status = preview ? "Camera paused" : "Starting camera";
                hint = preview ? "Toggle the camera to reconnect." : "Allow camera access if prompted.";
            }
        }
        else if (problem != null) status = "Camera unavailable";

        float height = live ? width * preview.height / preview.width : hint == null ? 0 : 52 * scale;
        Color previous = GUI.color;
        GUI.color = new Color32(18, 25, 35, 239);
        GUI.DrawTexture(new Rect(margin, margin, width, bar + height), Texture2D.whiteTexture);
        GUI.color = live && tracking.Tracking ? new Color32(83, 230, 158, 255)
            : tracker != null || problem != null ? new Color32(255, 191, 89, 255) : Color.gray;
        GUI.DrawTexture(new Rect(margin + 12 * scale, margin + 14 * scale, 8 * scale, 8 * scale), Texture2D.whiteTexture);
        GUI.color = Color.white;
        text ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = true };
        text.normal.textColor = Color.white;
        text.fontSize = Mathf.RoundToInt(15 * scale);
        text.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(margin + 26 * scale, margin, width - 112 * scale, bar), status, text);
        if (live)
            GUI.DrawTexture(new Rect(margin, margin + bar, width, height), preview);
        else if (hint != null)
        {
            text.fontStyle = FontStyle.Normal;
            text.fontSize = Mathf.RoundToInt(13 * scale);
            GUI.Label(new Rect(margin + 10 * scale, margin + bar, width - 20 * scale, height), hint, text);
        }

        toggle ??= new GUIStyle(GUI.skin.button);
        toggle.fontSize = Mathf.RoundToInt(13 * scale);
        string action = tracker != null ? "C  Off" : problem == null ? "C  On" : "C  Retry";
        if (GUI.Button(new Rect(margin + width - 76 * scale, margin + 5 * scale, 70 * scale, bar - 10 * scale), action, toggle))
            Toggle();
        GUI.color = previous;
    }
}
