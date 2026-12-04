using System;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public static class ExtraHandles
    {
        public static void DrawCircle(Vector3 position, float radius) => DrawCircle(position, radius, Vector3.up);
        public static void DrawCircle(Vector3 position, float radius, Vector3 up, float screenSpaceSize = -1f)
        {
            DrawInternalCircle(position, radius, up, screenSpaceSize);
        }

        public static void DrawDottedCircle(Vector3 position, float radius, float screenSpaceSize) => DrawDottedCircle(position, radius, Vector3.up, screenSpaceSize);
        public static void DrawDottedCircle(Vector3 position, float radius, Vector3 up, float screenSpaceSize)
        {
            DrawInternalCircle(position, radius, up, screenSpaceSize);
        }

        private static void DrawInternalCircle(Vector3 position, float radius, Vector3 up, float screenSpaceSize)
        {
            Vector3 normal;
            if (Vector3.Cross(up, Vector3.up) != Vector3.zero)
            {
                normal = Vector3.Cross(up, Vector3.up).normalized;
            }
            else if (Vector3.Cross(up, Vector3.right) != Vector3.zero)
            {
                normal = Vector3.Cross(up, Vector3.right).normalized;
            }
            else if (Vector3.Cross(up, Vector3.forward) != Vector3.zero)
            {
                normal = Vector3.Cross(up, Vector3.forward).normalized;
            }
            else
            {
                throw new ArgumentException("up vector can't be the zero vector");
            }

            const float corners = 20;
            var offset = normal * radius;
            for (var i = 0; i < corners; i++)
            {
                var q0 = Quaternion.AngleAxis(360 * (i / corners), up);
                var q1 = Quaternion.AngleAxis(360 * ((i + 1) / corners), up);

                var a = position + q0 * offset;
                var b = position + q1 * offset;

                if (screenSpaceSize > 0)
                {
                    Handles.DrawDottedLine(a, b, screenSpaceSize);
                }
                else
                {
                    Handles.DrawLine(a, b);
                }
            }
        }
    }
}