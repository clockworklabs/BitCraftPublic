using System;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public class TooltipsInteractability : MonoBehaviour
    {
        private static SapStem<bool> OnInteractabilityStem { get; } = new();
        public static SapTargets<bool> OnInteractability => OnInteractabilityStem.Targets;

        private static TooltipsInteractability Instance { get; set; }

        private static bool _alwaysInteracting;
        private static bool AlwaysInteracting
        {
            get => _alwaysInteracting;
            set
            {
                if (_alwaysInteracting == value) return;

                _alwaysInteracting = value;

                UpdateInteracting();
            }
        }

        private static bool _holdingShift;
        private static bool HoldingShift
        {
            get => _holdingShift;
            set
            {
                if (_holdingShift == value) return;

                _holdingShift = value;

                UpdateInteracting();
            }
        }

        private static bool _interacting;
        public static bool Interacting
        {
            get => _interacting;
            private set
            {
                if (_interacting == value) return;

                _interacting = value;
                OnInteractabilityStem.Send(value);
            }
        }

        static TooltipsInteractability()
        {
            GameObject go;
            var instance = FindAnyObjectByType<TooltipsInteractability>();
            if (instance != null)
            {
                go = instance.gameObject;
            }
            else
            {
                go = new GameObject("TooltipsInteractability");
                instance = go.AddComponent<TooltipsInteractability>();
            }

            DontDestroyOnLoad(go);
            Instance = instance;

            UserPrefs.TooltipAlwaysInteractable.ValueChanged += SetAlwaysInteracting;
            SetAlwaysInteracting(UserPrefs.TooltipAlwaysInteractable);
        }

        private void Update()
        {
            HoldingShift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }

        private static void UpdateInteracting() => Interacting = HoldingShift || AlwaysInteracting;

        private static void SetAlwaysInteracting(bool value) => AlwaysInteracting = value;
    }
}