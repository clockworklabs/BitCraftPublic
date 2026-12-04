using MS.Shell.Editor;
using UnityEngine;

public static class Cheat
{
    private static bool enabled = false;
    public static void Run(string cheat)
    {
        DockerUtil.GetContainer("game", containerName =>
        {
            if (containerName == "")
            {
                Debug.LogError("Could not find the game container. Confirm that the game container is running with 'docker ps'");
            }
            else
            {
                var command = $"docker exec {containerName} ./target/release/cheats {cheat}";
                enabled = false;
                var operation = Execute.Run(command);
                operation.onExit += exitCode =>
                {
                    enabled = true;
                };
                operation.onLog += (l, log) =>
                {
                    if (l == EditorShell.LogType.Error)
                    {
                        Debug.LogError(log);
                    }
                    else
                    {
                        Debug.Log(log);
                    }
                };
            }
        });
    }
}