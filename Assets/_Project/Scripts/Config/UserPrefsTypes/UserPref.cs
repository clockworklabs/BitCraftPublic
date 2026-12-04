using System;

namespace BitCraft
{
    public interface IUserPref
    {
        event Action OnDirty;

        string Label { get; }
        string Name { get; }
        bool IsDefault { get; }
        bool HasUnsavedChanges { get; }

        void Apply();
        void Save();
        void Revert();
        void Reset();
    }

    public abstract class UserPref<T> : UserPref
    {
        public override event Action OnDirty;
        public event Action<T> ValueChanged;
        public event Action<T> ValueSaved;

        private bool Initialized { get; set; }

        private T _value;
        public T Value
        {
            get
            {
                Init();
                return _value;
            }
            private set
            {
                if (_value.Equals(value)) return;

                _value = value;
                TargetValue = value;

                ValueChanged?.Invoke(value);
            }
        }

        private T _targetValue;
        public T TargetValue
        {
            get
            {
                Init();
                return _targetValue;
            }
            set
            {
                _targetValue = Validate(value);

                OnDirty?.Invoke();
            }
        }

        public T DefaultValue { get; }
        public override bool IsDefault => Value.Equals(DefaultValue);
        public override bool IsDirty => !Value.Equals(TargetValue);

        protected UserPref(string label, T defaultValue, string name) : base(label, name)
        {
            DefaultValue = defaultValue;
        }

        private void Init()
        {
            if (Initialized) return;

            _value = GetFromPlayerPrefs(Name, DefaultValue);
            _targetValue = _value;

            Initialized = true;
        }

        protected virtual T Validate(T value) => value;

        protected abstract T GetFromPlayerPrefs(string name, T defaultValue);
        protected abstract void SetInPlayerPrefs(string name, T value);

        public override void Apply()
        {
            Value = TargetValue;
        }

        public override void Save()
        {
            SetInPlayerPrefs(Name, TargetValue);

            ValueSaved?.Invoke(TargetValue);
        }

        public override void Revert()
        {
            TargetValue = GetFromPlayerPrefs(Name, DefaultValue);
            Apply();
        }

        public override void Reset()
        {
            TargetValue = DefaultValue;
            Apply();
        }

        public static implicit operator T(UserPref<T> userPref) => userPref.Value;
    }

    public abstract class UserPref : IUserPref
    {
        public event Action<string> OnNewLabel;
        public abstract event Action OnDirty;
        event Action IUserPref.OnDirty
        {
            add => OnDirty += value;
            remove => OnDirty -= value;
        }
        public string Label { get; private set; }
        string IUserPref.Label => Label;
        public string Name { get; }
        string IUserPref.Name => Name;
        public abstract bool IsDefault { get; }
        bool IUserPref.IsDefault => IsDefault;
        public abstract bool IsDirty { get; }
        bool IUserPref.HasUnsavedChanges => IsDirty;

        protected UserPref(string label, string name)
        {
            Label = label;
            Name = $"{UserPrefs.VersionPrefix}{name}";

            UserPrefs.Register(this);
        }

        public void UpdateLabel(string value)
        {
            Label = value;

            OnNewLabel?.Invoke(value);
        }

        public abstract void Apply();
        void IUserPref.Apply() => Apply();
        public abstract void Save();
        void IUserPref.Save() => Save();

        public abstract void Revert();
        void IUserPref.Revert() => Revert();

        public abstract void Reset();
        void IUserPref.Reset() => Reset();
    }
}