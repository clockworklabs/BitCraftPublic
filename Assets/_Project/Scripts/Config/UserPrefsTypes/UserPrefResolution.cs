using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefResolution : UserPrefEnum
    {
        public new event Action<Resolution> ValueChanged;

        // Saved index can be out of range after switching monitors
        public new Resolution Value
        {
            get
            {
                var resolutions = Screen.resolutions;
                if (resolutions.Length == 0)
                {
                    return Screen.currentResolution;
                }

                var index = base.Value;
                return index >= 0 && index < resolutions.Length ? resolutions[index] : resolutions[^1];
            }
        }

        public UserPrefResolution(string label, int defaultValue, [CallerMemberName] string name = "") : base(label, defaultValue, GetOptions(), name)
        {
            base.ValueChanged += OnValueChanged;
        }

        private void OnValueChanged(int v)
        {
            ValueChanged?.Invoke(Value);
        }

        private static string[] GetOptions() => Screen.resolutions.Select(x => $"{x.width}x{x.height} {(int)x.refreshRateRatio.value}Hz").ToArray();

        public static implicit operator Resolution(UserPrefResolution userPrefResolution) => userPrefResolution.Value;
    }
}