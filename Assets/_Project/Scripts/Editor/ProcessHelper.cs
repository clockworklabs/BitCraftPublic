using System.Threading;
using UnityEngine;

public static class ProcessHelper
{
#if UNITY_EDITOR_OSX
    private static string userPath;

    // Unity launched from the Dock/Hub doesn't inherit the user's PATH, and tools like spacetime are often only added in the
    // shell's interactive rc file. Ask the user's own login shell (zsh, bash, fish...) once and reuse its PATH.
    public static string GetUserPath()
    {
        if (userPath != null)
        {
            return userPath;
        }

        const string marker = "__BITCRAFT_PATH__";
        var output = RunAndRead(GetLoginShell(), $"-l -i -c \"echo {marker}; /usr/bin/printenv PATH; echo {marker}\"");
        var start = output?.IndexOf(marker) ?? -1;
        var end = start < 0 ? -1 : output.IndexOf(marker, start + marker.Length);
        if (end > start)
        {
            userPath = output.Substring(start + marker.Length, end - start - marker.Length).Trim();
        }
        if (string.IsNullOrEmpty(userPath))
        {
            Debug.LogWarning("Couldn't read PATH from the login shell; falling back to Unity's PATH.");
            userPath = System.Environment.GetEnvironmentVariable("PATH") ?? "";
        }
        return userPath;
    }

    private static string GetLoginShell()
    {
        // $SHELL isn't guaranteed for GUI apps, so ask Directory Services first
        var dscl = RunAndRead("/usr/bin/dscl", $". -read /Users/{System.Environment.UserName} UserShell");
        var shell = dscl?.Replace("UserShell:", "").Trim();
        if (string.IsNullOrEmpty(shell) || !System.IO.File.Exists(shell))
        {
            shell = System.Environment.GetEnvironmentVariable("SHELL");
        }
        return string.IsNullOrEmpty(shell) || !System.IO.File.Exists(shell) ? "/bin/zsh" : shell;
    }

    private static string RunAndRead(string fileName, string arguments)
    {
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        try
        {
            using var proc = System.Diagnostics.Process.Start(psi);
            proc.StandardInput.Close();
            proc.ErrorDataReceived += (_, _) => { };
            proc.BeginErrorReadLine();
            var readTask = proc.StandardOutput.ReadToEndAsync();
            if (proc.WaitForExit(10000) && readTask.Wait(1000))
            {
                return readTask.Result;
            }
            proc.Kill();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Failed to run {fileName}: {e.Message}");
        }
        return null;
    }
#endif

    public static System.Diagnostics.Process StartTerminalProcess(string program, string args, string workingDir)
    {
        var startInfo = new System.Diagnostics.ProcessStartInfo();
        startInfo.WorkingDirectory = System.IO.Path.GetFullPath(workingDir);
#if UNITY_EDITOR_OSX
        Thread.Sleep(500); // hacky: waiting here because otherwise calling this multiples can fail to run a command
        string reOpenTerminalScript = "tell application \\\"Terminal\\\" to if not (exists window 1) then reopen";
        string activateTerminalScript = "tell application \\\"Terminal\\\" to activate";
        string openNewTab = "tell application \\\"System Events\\\" to tell process \\\"Terminal\\\" to keystroke \\\"t\\\" using command down";
        string runCommand = $"tell application \\\"Terminal\\\" to do script \\\"cd {workingDir} && {program} {args}\\\" in window 1";
        string osaScript = $"osascript -e \'{reOpenTerminalScript}\' -e \'{activateTerminalScript}\' -e \'{openNewTab}\' -e \'{runCommand}\'";
        string bashCommand = $" -c \"{osaScript}\"";

        startInfo.UseShellExecute = false;
        startInfo.FileName = "/bin/bash";
        startInfo.CreateNoWindow = false;
        startInfo.Arguments = bashCommand;
        Debug.Log($"[Run from {workingDir}]\nTerminal.app {startInfo.Arguments}");
#else
        startInfo.FileName = program;
        startInfo.Arguments = args;
        Debug.Log($"[Run from {workingDir}]\n{program} {args}");
#endif
        System.Diagnostics.Process p = new System.Diagnostics.Process();
        p.StartInfo = startInfo;
        p.Start();
        return p;
    }

    public static System.Diagnostics.Process StartProcessNoTerminal(string program, string args, string workingDir, bool redirectStdout = false, bool redirectStderr = false)
    {
        var startInfo = new System.Diagnostics.ProcessStartInfo();
        startInfo.CreateNoWindow = true;
        startInfo.UseShellExecute = !redirectStdout & !redirectStderr;
        startInfo.WorkingDirectory = System.IO.Path.GetFullPath(workingDir);
#if UNITY_EDITOR_OSX
        // Run directly instead of through Terminal so callers can wait on it and read its output
        startInfo.UseShellExecute = false;
        startInfo.FileName = "/bin/sh";
        startInfo.Arguments = $"-c \"{(program + " " + args).Replace("\"", "\\\"")}\"";
        startInfo.EnvironmentVariables["PATH"] = GetUserPath();
        Debug.Log($"[Run from {workingDir}]\n{program} {args}");
#else
        startInfo.FileName = program;
        startInfo.Arguments = args;
        Debug.Log($"[Run from {workingDir}]\n{program} {args}");
#endif
        System.Diagnostics.Process p = new System.Diagnostics.Process();
        p.StartInfo = startInfo;
        if (redirectStdout) { p.StartInfo.RedirectStandardOutput = true; }
        if (redirectStderr) { p.StartInfo.RedirectStandardError = true; }
        p.Start();
        return p;
    }
}