using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefTextInput : RishElement<UserPrefTextInputProps, UserPrefTextInputState>, IPropsListener
    {
        private UserPrefString Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefString;

            if (Pref == null) return;

            Pref.OnNewLabel += Sappy.SetLabel;
            Pref.ValueChanged += Sappy.SetValue;
            Pref.OnDirty += Sappy.OnDirtyValue;

            SetLabel(Pref.Label);
            OnDirtyValue();
        }

        void IPropsListener.PropsWillChange()
        {
            if (Pref == null) return;

            Pref.OnNewLabel -= Sappy.SetLabel;
            Pref.ValueChanged -= Sappy.SetValue;
            Pref.OnDirty -= Sappy.OnDirtyValue;
        }

        protected override Element Render() => Pref != null
            ? HStack.Create(
                className: "align-items-center",
                gap: 3,
                children: new Children
                {
                    P.Create(
                        text: State.label),
                    FlexibleRTL.Create(
                        className: "flex-grow-1"
                    ),
                    TextInput.Create(
                        className: "settings-text-input",
                        value: State.value,
                        onChange: OnChanged)
                })
            : Element.Null;

        [SapTarget]
        private void OnDirtyValue() => SetValue(Pref.TargetValue);

        [SapTarget]
        private void SetLabel(string v) => SetLabel((RishString)v);

        private void OnChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                value = Pref.DefaultValue;
            }

            Pref.TargetValue = value;

            if (Props.autoSave)
            {
                Pref.Apply();
                Pref.Save();
                // TODO: The UserPref itself should know if it's auto save or not
                PlayerPrefs.Save();
            }
        }

        [SapTarget]
        private void SetValue(string v) => SetValue((RishString)v);
    }

    [RishValueType]
    public struct UserPrefTextInputProps
    {
        public RishString userPrefName;
        public bool autoSave;
    }

    [RishValueType]
    public struct UserPrefTextInputState
    {
        public RishString label;
        public RishString value;
    }
}