using System;
using BitCraft.UI.Randy;
using Motion;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft
{
    public class ManualUpdater : MonoBehaviour
    {
        private static SapStem<bool> OnStrugglingStem { get; } = new();
        public static SapTargets<bool> OnStruggling => OnStrugglingStem.Targets;

        private const bool DynamicMainUI = false;

        private static ManualUpdater Instance { get; set; }

        private int MainUIRefreshRate = 60;
        private float MainUIDeltaTime => 1 / (float)MainUIRefreshRate;

        private const float TargetDeltaTime = 1 / 120f;
        private const float MaxDeltaTime = 1 / 20f;
        private const float MaxWorldUpdatePercentage = 0.3f;
        private const float MinWorldUpdatePercentage = 0.01f;
        private const int BackgroundModeMainUIRefreshRate = 5;

        [SerializeField]
        private RishRoot _mainUI;
        private RishRoot MainUI => _mainUI;

        [SerializeField]
        private RishRoot _worldSpaceUI;
        private RishRoot WorldSpaceUI => _worldSpaceUI;

        private float MainDelta { get; set; }

        private const float StrugglingDeltaTimeLow = 1 / 45f;
        private const float StrugglingDeltaTimeHigh = 1 / 75f;

        public static float SmoothedDeltaTime
        {
            set => IsStruggling = IsStruggling ? value > StrugglingDeltaTimeHigh : value > StrugglingDeltaTimeLow;
        }
        public static bool _isStruggling;
        public static bool IsStruggling
        {
            get => _isStruggling;
            private set
            {
                if (_isStruggling == value) return;
                _isStruggling = value;
                OnStrugglingStem.Send(value);
            }
        }

#if UNITY_EDITOR
        private System.Diagnostics.Stopwatch Stopwatch { get; set; }
        private int FramesCount { get; set; }
        private double TotalTime { get; set; }

        private void OnDestroy()
        {
            Debug.Log($"Average Time per frame: {TotalTime / FramesCount}ms");
        }
#endif

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            MainUIRefreshRate = UserPrefs.UIRefreshRate;
            UserPrefs.UIRefreshRate.ValueChanged += RefreshRateChanged;

            MainUI.ManualUpdate = true;
            MainUI.ShouldRecordStepTime = DynamicMainUI;
            WorldSpaceUI.ManualUpdate = true;
            WorldSpaceUI.ChainRender = true;
        }

        private void RefreshRateChanged(int newValue)
        {
            MainUIRefreshRate = newValue;
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            FramesCount++;
            if (Stopwatch == null)
            {
                Stopwatch = System.Diagnostics.Stopwatch.StartNew();
            }
            else
            {
                Stopwatch.Restart();
            }
#endif

            SmoothedDeltaTime = Time.smoothDeltaTime;

            var deltaTime = Time.deltaTime;

            DoMotion.Step(deltaTime);

            float maxWorldUIStepTime;
            if (deltaTime > TargetDeltaTime)
            {
                if (deltaTime >= MaxDeltaTime)
                {
                    maxWorldUIStepTime = MinWorldUpdatePercentage * deltaTime;
                }
                else
                {
                    var t = Mathf.InverseLerp(TargetDeltaTime, MaxDeltaTime, deltaTime);
                    maxWorldUIStepTime = Mathf.Lerp(MaxWorldUpdatePercentage, MinWorldUpdatePercentage, t) * deltaTime;
                }
            }
            else
            {
                maxWorldUIStepTime = 0;
            }

            if (!BackgroundModeManager.IsEnabled)
            {
                WorldSpaceUI.MaxTargetTimePerStep = maxWorldUIStepTime;
                WorldSpaceUI.Step();
            }

            MainDelta += deltaTime;
            var refreshRate = BackgroundModeManager.IsEnabled ? BackgroundModeMainUIRefreshRate : MainUIRefreshRate;
            var mainFrames = (int)(MainDelta * refreshRate);
            if (mainFrames > 0)
            {
                if (DynamicMainUI && mainFrames > 1)
                {
                    MainUI.ChainRender = true;
                    MainUI.MaxTargetTimePerStep = MainUI.AverageStepTime / mainFrames;
                }
                else
                {
                    MainUI.ChainRender = false;
                    MainUI.MaxTargetTimePerStep = 0;
                }
                MainUI.Step();
                MainDelta -= mainFrames * MainUIDeltaTime;
            }

#if UNITY_EDITOR
            Stopwatch.Stop();
            TotalTime += Stopwatch.ElapsedMilliseconds;
#endif
        }

        public static void RegenTree()
        {
            UIState.CloseAllModals();
            UIState.CloseAllOpenInteriors();
            Instance.MainUI.RegenTree();
            Instance.WorldSpaceUI.RegenTree();
        }

        public static void ForceRender(int? nodeId = null)
        {
            Instance.MainUI.ForceRender(nodeId);
            Instance.WorldSpaceUI.ForceRender(nodeId);
        }
    }
}