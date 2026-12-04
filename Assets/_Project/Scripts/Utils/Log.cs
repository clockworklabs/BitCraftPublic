using BitCraft.Spacetime;
using System;
using BitCraft;
using UnityEngine;

internal static class Log
{
    private static string LogPrefix => $"[{DateTime.Now:HH:mm:ss.fff} - {Time.frameCount}]";

    public static string WorldInfo
    {
        get
        {
            var g = WorldRegionState.Region;
            return $"World {g.RegionWidthChunks}x{g.RegionHeightChunks}[{g.RegionIndex}]";
        }
    }

    public static void Verbose(object msg)
    {
#if BITCRAFT_PRODUCTION
        return;
#endif

#if UNITY_EDITOR
        if (!EditorUserPrefs.EnableVerboseLogs)
        {
            return;
        }
#endif

        Debug.Log($"{LogPrefix}[V] {msg}");
    }

    public static void Info(object msg)
    {
        Debug.Log($"{LogPrefix} {msg}");
    }

    public static void Warning(object msg)
    {
        Debug.LogWarning($"{LogPrefix} {msg}");
    }

    public static void Error(object msg)
    {
        Debug.LogError($"{LogPrefix} {msg}");
    }

    public static void Exception(Exception e)
    {
        Debug.LogException(e);
    }
}