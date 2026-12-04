using System;
using Sappy;
using UnityEngine;

namespace BitCraft
{
    public class LabelInspection : MonoBehaviour
    {
        private static SapStem<bool> OnInspectionStem { get; } = new();
        public static SapTargets<bool> OnInspection => OnInspectionStem.Targets;

        private static LabelInspection Instance { get; set; }

        private static bool _active;
        private static bool Active
        {
            get => _active;
            set
            {
                if (_active == value) return;

                _active = value;
                Inspecting = false;
            }
        }

        private static bool _inspecting;
        public static bool Inspecting
        {
            get => _inspecting;
            private set
            {
                if (_inspecting == value) return;

                _inspecting = value;
                OnInspectionStem.Send(value);
            }
        }

        static LabelInspection()
        {
            var go = new GameObject("LabelInspection");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LabelInspection>();
        }

        private void Update()
        {
            if (Active)
            {
                Inspecting = Input.GetKey(KeyCode.LeftControl) && Input.GetKey(KeyCode.LeftShift);
            }
        }

        public static void Activate() => Active = true;
        public static void Deactivate() => Active = false;
    }
}