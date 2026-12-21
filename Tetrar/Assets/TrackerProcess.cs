using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

// Keep video on a private pipe from the child process. The Unity main thread
// takes the newest frame without waiting for MediaPipe or queuing older frames.
internal sealed class TrackerProcess : IDisposable
{
    private readonly Process process;
    private string latestFrame;
    public volatile string LastError;
    public volatile bool OpeningCamera;
    public bool Exited => process.HasExited;

    private static string FindUv(string script)
    {
        string executable = Path.DirectorySeparatorChar == '\\' ? "uv.exe" : "uv";
        string bundled = Path.Combine(Path.GetDirectoryName(script), executable);
        if (!UnityEngine.Application.isEditor && File.Exists(bundled)) return bundled;

        // macOS apps launched from Finder don't inherit the user's shell PATH.
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (string path in new[] { Path.Combine(home, ".local", "bin", executable), "/opt/homebrew/bin/uv", "/usr/local/bin/uv" })
            if (File.Exists(path)) return path;
        return executable;
    }

    // Release builds carry an offline tracker in StreamingAssets/tracker:
    // a portable Python with MediaPipe and OpenCV already installed.
    private static string FindBundledPython(string trackerDirectory)
    {
        if (UnityEngine.Application.isEditor) return null;
        string python = Path.DirectorySeparatorChar == '\\'
            ? Path.Combine(trackerDirectory, "python", "python.exe")
            : Path.Combine(trackerDirectory, "python", "bin", "python3.12");
        return File.Exists(python) && File.Exists(Path.Combine(trackerDirectory, "track_hands.py")) ? python : null;
    }

    private static string BundleDirectory(string script) => Path.Combine(Path.GetDirectoryName(script), "tracker");

    public static bool IsBundled(string script) => FindBundledPython(BundleDirectory(script)) != null;

    public TrackerProcess(string script, int port)
    {
        if (!File.Exists(script)) throw new FileNotFoundException("Missing hand tracker", script);
        string bundle = BundleDirectory(script);
        string python = FindBundledPython(bundle);
        var info = new ProcessStartInfo
        {
            // -I ignores the player's own Python settings, -B keeps the app bundle unchanged.
            FileName = python ?? FindUv(script),
            WorkingDirectory = python != null ? bundle : Path.GetDirectoryName(script),
            Arguments = python != null
                ? $"-I -B track_hands.py --embedded --port {port}"
                : $"run --python 3.12 --script track_hands.py --embedded --port {port}",
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        process = new Process { StartInfo = info };
        process.OutputDataReceived += (_, line) =>
        {
            if (line.Data == "opening") OpeningCamera = true;
            else if (line.Data != null && line.Data.StartsWith("frame ", StringComparison.Ordinal))
                Interlocked.Exchange(ref latestFrame, line.Data.Substring(6));
        };
        process.ErrorDataReceived += (_, line) =>
        {
            if (!string.IsNullOrEmpty(line.Data)) LastError = line.Data;
        };
        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public string TakeFrame() => Interlocked.Exchange(ref latestFrame, null);

    public void Dispose()
    {
        try
        {
            if (!process.HasExited)
            {
                process.StandardInput.Close();
                if (!process.WaitForExit(1000)) process.Kill();
            }
        }
        catch (InvalidOperationException) { /* Process never started or already exited. */ }
        finally { process.Dispose(); }
    }
}
