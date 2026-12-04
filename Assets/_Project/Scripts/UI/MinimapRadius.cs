using System;
using Motion;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public static partial class MinimapRadius
    {
        public const int MinRadius = 250;
        public const int MaxRadius = 1500;
        public const int DefaultRadius = 500;

        private const int Step = 250;

        private static SapStem<float> OnValueChangedStem { get; } = new();
        public static SapTargets<float> OnValueChanged => OnValueChangedStem.Targets;

        private static float _value;
        public static float Value
        {
            get => _value;
            private set
            {
                if (Mathf.Approximately(_value, value)) return;
                _value = value;
                ValueSquared = value * value;

                OnValueChangedStem.Send(value);
            }
        }

        public static float ValueSquared { get; private set; }

        private static SpringAnimationId<float> Animation { get; set; }

        static MinimapRadius()
        {
            _value = UserPrefs.MinimapRadius.Value;
            ValueSquared = _value * _value;
            UserPrefs.MinimapRadius.ValueChanged += MinimapRadius_OnValueChanged;
        }

        private static void MinimapRadius_OnValueChanged(int value)
        {
            Animation.Stop();
            Animation = DoMotion.Spring(Sappy.GetRadius, Sappy.SetRadius, value);
        }

        [SapTarget(nested: false)]
        public static void ZoomOut() => ChangeMinimapRadius(Step);
        [SapTarget(nested: false)]
        public static void ZoomIn() => ChangeMinimapRadius(-Step);
        private static void ChangeMinimapRadius(int delta)
        {
            UserPrefs.MinimapRadius.TargetValue = UserPrefs.MinimapRadius.Value + delta;
            UserPrefs.MinimapRadius.Apply();
            UserPrefs.MinimapRadius.Save();
        }

        [SapTarget]
        private static float GetRadius() => Value;
        [SapTarget]
        private static void SetRadius(float value) => Value = value;
    }
}