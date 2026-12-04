using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

public class TextureResizer : MonoBehaviour
{
    public static void Resize(Texture2D[] textures, int newWidth, int newHeight, Action<Texture2D[]> callback)
    {
        var go = new GameObject("Texture Resize Operation");
        var resizer = go.AddComponent<TextureResizer>();
        resizer.StartCoroutine(ResizeCoroutine(textures, newWidth, newHeight, callback));
    }

    static IEnumerator ResizeCoroutine(Texture2D[] textures, int newWidth, int newHeight, Action<Texture2D[]> callback)
    {
        var handles = new List<JobHandle>();
        var jobs = new List<ResizeJob>();
        var outputTextures = new Texture2D[textures.Length];

        foreach (var tex in textures)
        {
            var input = new NativeArray<Color>(tex.GetPixels(), Allocator.Persistent);
            var output = new NativeArray<Color>(newWidth * newHeight, Allocator.Persistent);

            var job = new ResizeJob
            {
                inputWidth = tex.width,
                inputHeight = tex.height,
                inputArray = input,
                outputWidth = newWidth,
                outputHeight = newHeight,
                outputArray = output,
            };

            handles.Add(job.Schedule());
            jobs.Add(job);
        }

        for (var x = 0; x < handles.Count; x++)
        {
            var handle = handles[x];
            while (!handle.IsCompleted)
            {
                yield return null;
            }

            handle.Complete();

            outputTextures[x] = new Texture2D(newWidth, newHeight, TextureFormat.RGBA32, false);
            outputTextures[x].SetPixels(jobs[x].outputArray.ToArray());

            jobs[x].inputArray.Dispose();
            jobs[x].outputArray.Dispose();
        }

        callback(outputTextures);
    }

    // This algorithm was adapted from:
    // https://web.archive.org/web/20210506234020/http://wiki.unity3d.com/index.php/TextureScale
    // (Unity Bilinear Texture Resizer)
    [BurstCompile(FloatPrecision.High, FloatMode.Default)]
    private struct ResizeJob : IJob
    {
        public int inputWidth;
        public int inputHeight;
        public NativeArray<Color> inputArray;

        public int outputWidth;
        public int outputHeight;
        public NativeArray<Color> outputArray;

        public void Execute()
        {
            var ratioX = 1.0f / ((float)outputWidth / (inputWidth - 1));
            var ratioY = 1.0f / ((float)outputHeight / (inputHeight - 1));

            for (var y = 0; y < outputHeight; y++)
            {
                int yFloor = (int)Mathf.Floor(y * ratioY);
                var y1 = yFloor * inputWidth;
                var y2 = (yFloor + 1) * inputWidth;
                var yw = y * outputWidth;

                for (var x = 0; x < outputWidth; x++)
                {
                    int xFloor = (int)Mathf.Floor(x * ratioX);
                    var xLerp = x * ratioX - xFloor;
                    outputArray[yw + x] = ColorLerpUnclamped(ColorLerpUnclamped(inputArray[y1 + xFloor], inputArray[y1 + xFloor + 1], xLerp),
                                                             ColorLerpUnclamped(inputArray[y2 + xFloor], inputArray[y2 + xFloor + 1], xLerp),
                                                             y * ratioY - yFloor);
                }
            }
        }

        private static Color ColorLerpUnclamped(Color c1, Color c2, float value)
        {
            return new Color(c1.r + (c2.r - c1.r) * value,
                              c1.g + (c2.g - c1.g) * value,
                              c1.b + (c2.b - c1.b) * value,
                              c1.a + (c2.a - c1.a) * value);
        }
    }
}