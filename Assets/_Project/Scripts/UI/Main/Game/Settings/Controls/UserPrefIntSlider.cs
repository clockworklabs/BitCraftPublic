using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefIntSlider : RishElement<UserPrefIntSliderProps, UserPrefIntSliderState>, IPropsListener
    {
        private UserPrefInt Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefInt;

            if (Pref == null) return;

            Pref.OnNewLabel += Sappy.SetLabel;
            Pref.ValueChanged += SappyState.SetValue;
            Pref.OnDirty += Sappy.OnDirtyValue;

            SetLabel(Pref.Label);
            OnDirtyValue();
        }

        void IPropsListener.PropsWillChange()
        {
            if (Pref == null) return;

            Pref.OnNewLabel -= Sappy.SetLabel;
            Pref.ValueChanged -= SappyState.SetValue;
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
                    HStack.Create(
                        className: "align-items-center",
                        children: new Children
                        {
                            NumericInput.Create(
                                className: "settings-numeric-input",
                                value: State.value,
                                range: Pref.Range,
                                onChange: OnChanged),
                            Slider.Create(
                                className: new ClassName
                                {
                                    "settings-slider",
                                    "mx-3"
                                },
                                value: State.value,
                                range: Pref.Range,
                                step: 1,
                                isInteger: true,
                                action: OnChanged)
                        })
                })
            : Element.Null;

        [SapTarget]
        private void OnDirtyValue() => SetValue(Pref.TargetValue);

        [SapTarget]
        private void SetLabel(string v) => SetLabel((RishString)v);

        private void OnChanged(float value) => OnChanged((int)value);

        private void OnChanged(int value)
        {
            Pref.TargetValue = value;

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
    public struct UserPrefIntSliderProps
    {
        public RishString userPrefName;
        public bool autoSave;
    }

    [RishValueType]
    public struct UserPrefIntSliderState
    {
        public RishString label;
        public int value;
    }
}