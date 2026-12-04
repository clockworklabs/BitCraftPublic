using System;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Tests
{
    [ExecuteInEditMode]
    public class X_WorldGenResults : MonoBehaviour
    {
        private static X_WorldGenResults _instance;
        [SerializeField] private X_WorldGenInfo _worldGenInfo;
        public X_WorldGenInfo WorldGenInfo => _worldGenInfo;

        private DateTime _startTime;
        public DateTime StartTime => _startTime;

        private DateTime _endTime;
        public DateTime EndTime => _endTime;

        private double _durationSeconds;
        public double DurationSeconds => _durationSeconds;

        public bool CollectResults;
        public static bool CollectResults_Instance => _instance != null && _instance.CollectResults;

        [Range(0, 1)] public float BuildingMarkerAlpha = .5f;
        [Range(10, 200)] public float BuildingMarkerRadius = 100f;

        public void OnEnable()
        {
            _instance = this;
        }

        public void Initialize(X_WorldGenInfo worldGenInfo, DateTime startTime, DateTime endTime, double durationSeconds)
        {
            _worldGenInfo = worldGenInfo;

            _startTime = startTime;
            _endTime = endTime;
            _durationSeconds = durationSeconds;
        }

        public static void InitializeInstance(X_WorldGenInfo worldGenInfo, DateTime startTime, DateTime endTime,
            double durationSeconds)
        {
            if (_instance == null ||
                !_instance.CollectResults) return;

            _instance.Initialize(worldGenInfo, startTime, endTime, durationSeconds);
        }
    }
}