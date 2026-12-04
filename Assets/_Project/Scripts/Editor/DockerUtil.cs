using MS.Shell.Editor;

public static class DockerUtil
{
    public static void GetContainer(string name, System.Action<string> onDone)
    {
        var command = $"docker ps -q --filter \"name={name}\"";
        var operation = Execute.Run(command);
        var logged = false;
        operation.onLog += (l, log) =>
        {
            logged = true;
            if (l == EditorShell.LogType.Error)
            {
                UnityEngine.Debug.LogError(log);
                onDone("");
            }
            else
            {
                onDone(log);
            }
        };
        operation.onExit += exitCode =>
        {
            if (!logged)
            {
                onDone("");

            }
        };

    }

}