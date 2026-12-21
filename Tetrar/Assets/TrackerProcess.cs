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

    public TrackerProcess(string script, int port)
    {
        if (!File.Exists(script)) throw new FileNotFoundException("Missing hand tracker", script);
        var info = new ProcessStartInfo
        {
            FileName = FindUv(script),
            WorkingDirectory = Path.GetDirectoryName(script),
            Arguments = $"run --python 3.12 --script track_hands.py --embedded --port {port}",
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
