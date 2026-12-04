using System;
using System.Runtime.CompilerServices;
using BitCraft.Multiplatform;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefDisplayMode : UserPrefEnum
    {
        public new event Action<FullScreenMode> ValueChanged;

        public new FullScreenMode Value => ParseValue(base.Value);

        public UserPrefDisplayMode(string label, string[] options, [CallerMemberName] string name = "") : base(label, 0, options, name)
        {
            base.ValueChanged += OnValueChanged;
        }

        private void OnValueChanged(int v)
        {
            ValueChanged?.Invoke(Value);
        }

        private static FullScreenMode ParseValue(int index)
        {
            switch (index)
            {
                case 1:
                    return FullScreenMode.FullScreenWindow;
                case 2:
                    return FullScreenMode.Windowed;
                default:
                    if (Multi.Platform == Platform.Windows)
                    {
                        return FullScreenMode.ExclusiveFullScreen;
                    }

                    if (Multi.Platform == Platform.Mac)
                    {
                        return FullScreenMode.MaximizedWindow;
                    }

                    return FullScreenMode.FullScreenWindow;
            }
        }

        public static implicit operator FullScreenMode(UserPrefDisplayMode userPref) => userPref.Value;
    }
}