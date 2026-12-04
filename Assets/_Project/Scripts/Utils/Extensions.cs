using System;
using System.Linq;
using BitCraft.Spacetime;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Threading.Tasks;
using System.Threading;

public static class Extensions
{
    public static Vector2 xz(this Vector3 v)
    {
        return new Vector2(v.x, v.z);
    }

    public static Vector3 xyz(this Vector2 v, float y = 0)
    {
        return new Vector3(v.x, y, v.y);
    }

    public static bool IsInfinityOrNaN(this Vector3 v)
    {
        return float.IsInfinity(v.x) | float.IsNaN(v.x) |
            float.IsInfinity(v.y) | float.IsNaN(v.y) |
            float.IsInfinity(v.z) | float.IsNaN(v.z);
    }

    public static HexDirection OppositeDirection(this HexDirection direction)
    {
        int d = ((int)direction + 6) % 12;
        return (HexDirection)d;
    }

    public static List<T> Clone<T>(this List<T> list)
    {
        int c = list.Count;
        var r = new List<T>(c);
        foreach (var e in list)
        {
            r.Add(e);
        }
        return r;
    }

    //https://forum.unity.com/threads/how-to-assign-matrix4x4-to-transform.121966/
    public static void SetLocalMatrix(this Transform transform, Matrix4x4 matrix)
    {
        transform.localScale = matrix.ExtractScale();
        transform.localRotation = matrix.ExtractRotation();
        transform.localPosition = matrix.ExtractPosition();
    }

    public static Quaternion ExtractRotation(this Matrix4x4 matrix)
    {
        // Adapted from: http://www.euclideanspace.com/maths/geometry/rotations/conversions/matrixToQuaternion/index.htm
        Quaternion q = new Quaternion();
        q.w = Mathf.Sqrt(Mathf.Max(0, 1 + matrix[0, 0] + matrix[1, 1] + matrix[2, 2])) / 2;
        q.x = Mathf.Sqrt(Mathf.Max(0, 1 + matrix[0, 0] - matrix[1, 1] - matrix[2, 2])) / 2;
        q.y = Mathf.Sqrt(Mathf.Max(0, 1 - matrix[0, 0] + matrix[1, 1] - matrix[2, 2])) / 2;
        q.z = Mathf.Sqrt(Mathf.Max(0, 1 - matrix[0, 0] - matrix[1, 1] + matrix[2, 2])) / 2;
        q.x *= Mathf.Sign(q.x * (matrix[2, 1] - matrix[1, 2]));
        q.y *= Mathf.Sign(q.y * (matrix[0, 2] - matrix[2, 0]));
        q.z *= Mathf.Sign(q.z * (matrix[1, 0] - matrix[0, 1]));
        return q;
    }

    public static Vector3 ExtractPosition(this Matrix4x4 matrix)
    {
        Vector3 position;
        position.x = matrix.m03;
        position.y = matrix.m13;
        position.z = matrix.m23;
        return position;
    }

    public static Vector3 ExtractScale(this Matrix4x4 matrix)
    {
        Vector3 scale;
        scale.x = new Vector4(matrix.m00, matrix.m10, matrix.m20, matrix.m30).magnitude;
        scale.y = new Vector4(matrix.m01, matrix.m11, matrix.m21, matrix.m31).magnitude;
        scale.z = new Vector4(matrix.m02, matrix.m12, matrix.m22, matrix.m32).magnitude;
        return scale;
    }

    public static ulong ToUlongARGB(this Color32 c)
    {
        return (ulong)c.a << 24 | (ulong)c.r << 16 | (ulong)c.g << 8 | c.b;
    }

    public static Color32 ToColorARGB(this ulong c)
    {
        var a = (c >> 24) & 0xFF;
        var r = (c >> 16) & 0xFF;
        var g = (c >> 8) & 0xFF;
        var b = c & 0xFF;
        return new Color32((byte)r, (byte)g, (byte)b, (byte)a);
    }

    public static uint ToUintARGB(this Color color)
    {
        var c = (Color32)color;
        return (uint)c.a << 24 | (uint)c.r << 16 | (uint)c.g << 8 | (uint)c.b;
    }

    public static Color ToColorARGB(this uint c)
    {
        var a = (c >> 24) & 0xFF;
        var r = (c >> 16) & 0xFF;
        var g = (c >> 8) & 0xFF;
        var b = c & 0xFF;
        return new Color32((byte)r, (byte)g, (byte)b, (byte)a);
    }

    public static async Task<(bool success, T result)> SetTimeout<T>(this Task<T> task, int timeoutMs)
    {
        if (await Task.WhenAny(task, Task.Delay(timeoutMs)) == task)
        {
            return (true, task.Result);
        }
        else
        {
            return (false, default);
        }
    }

    /// <summary>
    /// Gives a numeric representation of how well a dictionary is hashed (ie. how close to O(1) item access is). Efficiency is always between [0..1], 1 being good and 0 being bad
    /// </summary>
    /// <typeparam name="K"></typeparam>
    /// <typeparam name="V"></typeparam>
    /// <param name="dict"></param>
    /// <param name="logStats"></param>
    /// <param name="logResult"></param>
    /// <returns>1 means no collisions. 0.9+ means generally good hashing. 0.7+ means ok hashing. 0 means you might be better off iterating over an array</returns>
    /// <exception cref="ArgumentException"></exception>
    public static double DBG_CheckHashingEfficiency<K, V>(this Dictionary<K, V> dict, bool logStats = true, bool logResult = true)
    {
        if (dict.Count == 0)
        {
            throw new ArgumentException("Dictionary can't be empty");
        }

        var buckets = (int[])dict.GetType().GetField("_buckets", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(dict);
        var entries = (Array)dict.GetType().GetField("_entries", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(dict);
        var fiNext = entries.GetType().GetElementType().GetField("next");

        var dictSize = dict.Count;
        int filledBuckets = 0;
        int shallowBuckets = 0;
        int deepestBucket = -1;
        foreach (var b in buckets)
        {
            if (b <= 0)
            {
                continue;
            }

            filledBuckets++;
            int ind = b;
            int depth = 0;
            while (ind >= 0)
            {
                var v = entries.GetValue(ind);
                ind = (int)fiNext.GetValue(v);
                depth++;
            }

            deepestBucket = Math.Max(deepestBucket, depth);
            if (depth == 1)
            {
                shallowBuckets++;
            }
        }

        float itemsPerBucket = (float)dictSize / filledBuckets;

        if (logStats)
        {
            Debug.LogError("Items in dict: " + dictSize); //Dict size 'S' (number of elements, NOT capacity (ie. NOT number of buckets))
            Debug.LogError("Filled buckets: " + filledBuckets); //How many filled buckets it has (same as S means O(1) access)
            Debug.LogError("Avg items per bucket: " + itemsPerBucket); //Avg items per bucket (the closer it is to 1 the less collisions you have)
            Debug.LogError("Shallow buckets: " + shallowBuckets); //Number of shallow buckets ie. buckets with no collisions (you want this to match S)
            Debug.LogError("Deepest bucket: " + deepestBucket); //Deepest bucket ie. one with most collisions (if it's 1 then your access is O(1), if it's S then your access is O(n))
        }

        //S = dict size, x = avg items per bucket
        //((S - (x - 1)) / S) ^ (sqrt(S)) * (1 - (x - 1) / sqrt(s))
        //This will return 1 for perfect hashing and 0 where avg bucket size >= sqrt(dict size)
        double efficiency = Math.Max(0, Math.Pow((dictSize - (itemsPerBucket - 1)) / dictSize, Math.Sqrt(dictSize)) *
            (1 - (itemsPerBucket - 1) / Math.Sqrt(dictSize))); //Because it looks nice
        if (logResult)
        {
            Debug.LogError("Hashing efficiency: " + efficiency);
        }

        return efficiency;
    }
}