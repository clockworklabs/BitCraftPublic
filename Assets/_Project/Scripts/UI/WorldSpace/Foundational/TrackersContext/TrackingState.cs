using System;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public static class TrackingState
    {
        private static SapStem<ulong> OnTrackingStem { get; } = new();
        public static SapTargets<ulong> OnTracking => OnTrackingStem.Targets;

        public static ulong EntityId => Get();

        public static void Track(ulong entityId) => Save(entityId);
        public static void Clear() => Save(0);

        public static void Toggle(ulong entityId)
        {
            if (EntityId == entityId)
            {
                Clear();
            }
            else
            {
                Track(entityId);
            }
        }

        private static void Save(ulong value)
        {
            var v1 = (int)(value & uint.MaxValue);
            var v2 = (int)(value >> 32);

            PlayerPrefs.SetInt("TrackingId_1", v1);
            PlayerPrefs.SetInt("TrackingId_2", v2);
            PlayerPrefs.Save();

            OnTrackingStem.Send(value);
        }

        private static ulong Get()
        {
            var v1 = PlayerPrefs.GetInt("TrackingId_1", 0);
            var v2 = PlayerPrefs.GetInt("TrackingId_2", 0);

            long value = v2;
            value <<= 32;
            value |= (uint)v1;
            return (ulong)value;
        }
    }
}