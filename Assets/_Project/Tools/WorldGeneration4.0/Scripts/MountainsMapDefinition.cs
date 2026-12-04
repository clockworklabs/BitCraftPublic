using System;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Peaks
{
    [Serializable]
    public struct Mountain
    {
        public Vector2 center;
        public float radius;
        public int height;
        public Vector2 peakOffset;
        public AnimationCurve shape;
    }

    public class MountainsMapDefinition : ScriptableObject
    {
        [SerializeField]
        private Mountain[] _mountains;
        private Mountain[] Mountains => _mountains;

        public int Count => Mountains?.Length ?? 0;

        public Mountain this[int i] => Mountains[i];
    }
}