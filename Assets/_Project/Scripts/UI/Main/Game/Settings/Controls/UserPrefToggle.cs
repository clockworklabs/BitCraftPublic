using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefToggle : RishElement<UserPrefToggleProps, UserPrefToggleState>, IPropsListener
    {
        private UserPrefBool Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefBool;

            if (Pref == null) return;

            Pref.OnNewLabel += Sappy.SetLabel;
            Pref.ValueChanged += SappyState.SetIsOn;
            Pref.OnDirty += Sappy.OnDirtyValue;

            SetLabel(Pref.Label);
            OnDirtyValue();
        }
        void IPropsListener.PropsWillChange()
        {
            if (Pref == null) return;

            Pref.OnNewLabel -= Sappy.SetLabel;
            Pref.ValueChanged -= SappyState.SetIsOn;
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
                    Toggle.Create(
                        State.isOn,
                        action: OnToggled)
                })
            : Element.Null;

        [SapTarget]
        private void OnDirtyValue() => SetIsOn(Pref.TargetValue);

        [SapTarget]
        private void SetLabel(string v) => SetLabel((RishString)v);

        private void OnToggled(bool isOn)
        {
            Pref.TargetValue = isOn;

            if (Props.autoSave)
            {
                Pref.Apply();
                Pref.Save();
                // TODO: The UserPref itself should know if it's auto save or not
                PlayerPrefs.Save();
            }
        }
    }

    [RishValueType]
    public struct UserPrefToggleProps
    {
        public RishString userPrefName;
        public bool autoSave;
    }

    [RishValueType]
    public struct UserPrefToggleState
    {
        public RishString label;
        public bool isOn;
    }
}