using System;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace BitCraft
{
    public class UserPrefEnum<T> : UserPrefEnum where T : struct, Enum
    {
        public new event Action<T> ValueChanged;

        public new T Value => (T)(object)base.Value;

        public UserPrefEnum(string label, T defaultValue, [CallerMemberName] string name = "") : base(label, (int)(object)defaultValue, Enum.GetNames(typeof(T)), name)
        {
            base.ValueChanged += OnValueChanged;
        }
        public UserPrefEnum(string label, T defaultValue, string[] options, [CallerMemberName] string name = "") : base(label, (int)(object)defaultValue, options, name)
        {
            base.ValueChanged += OnValueChanged;
        }

        private void OnValueChanged(int _) => ValueChanged?.Invoke(Value);

        public static implicit operator T(UserPrefEnum<T> userPref) => userPref.Value;
    }

    public class UserPrefEnum : UserPrefInt
    {
        private string[] Options { get; }

        private ReadOnlyCollection<string> _readOnlyOptions;
        public ReadOnlyCollection<string> AllOptions => _readOnlyOptions ??= new ReadOnlyCollection<string>(Options);

        protected UserPrefEnum(string label, int defaultValue, string[] options, [CallerMemberName] string name = "") : base(label, defaultValue, new Vector2Int(0, options.Length - 1), name)
        {
            Options = options;
        }
    }
}