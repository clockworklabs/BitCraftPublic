using MS.Shell.Editor;
using System;
using System.Collections.Generic;
using UnityEngine;

public static class Execute
{
    public static EditorShell.Operation Run(string command)
    {
#if UNITY_EDITOR_OSX || UNITY_EDITOR_LINUX
        var options = new EditorShell.Options() {
            environmentVars = new Dictionary<string, string>(){
                {"PATH","/usr/bin:/usr/local/bin"},
            }
        };
        return EditorShell.Execute(command, options);
#else
        return EditorShell.Execute(command);
#endif
    }

    public static void Single(string command, Action<bool> done, Action<string> onLog = null)
    {
        var operation = Run(command);
        operation.onExit += code =>
        {
            if (code != 0)
            {
                Debug.LogError($"Command '{command}' failed with code={code}.");
                done?.Invoke(false);
            }
            else
            {
                done?.Invoke(true);
            }
        };
        operation.onLog += (logType, log) =>
        {
            if (logType != EditorShell.LogType.Error)
            {
                onLog?.Invoke(log);
            }
        };
    }

    public static void Sequential(List<string> command, Action done)
    {
        if (command.Count == 0)
        {
            done?.Invoke();
            return;
        }

        Single(command[0], ok =>
        {
            if (ok)
            {
                Sequential(command.GetRange(1, command.Count - 1), done);
            }
        });
    }
}