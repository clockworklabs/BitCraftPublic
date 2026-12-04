using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefQualitySlider : RishElement<UserPrefQualitySliderProps, UserPrefQualitySliderState>, IPropsListener
    {
        private UserPrefEnum Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefEnum;

            if (Pref == null) return;

            Pref.OnNewLabel += Sappy.SetLabel;
            Pref.ValueChanged += SappyState.SetIndex;
            Pref.OnDirty += Sappy.OnDirtyValue;

            SetLabel(Pref.Label);
            OnDirtyValue();
        }

        void IPropsListener.PropsWillChange()
        {
            if (Pref == null) return;

            Pref.OnNewLabel -= Sappy.SetLabel;
            Pref.ValueChanged -= SappyState.SetIndex;
            Pref.OnDirty -= Sappy.OnDirtyValue;
        }

        protected override Element Render() => Pref != null
            ? HStack.Create(
                className: new ClassName
                {
                    "settings-quality-slider",
                    "align-items-center"
                },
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
                        gap: 1,
                        children: new Children
                        {
                            P.Create(text: Pref.AllOptions[State.index]),
                            Slider.Create(
                                className: new ClassName
                                {
                                    "settings-slider",
                                    "mx-3"
                                },
                                value: State.index,
                                range: Pref.Range,
                                step: 1,
                                isInteger: true,
                                action: OnChanged,
                                showNotches: true)
                        })
                })
            : Element.Null;

        [SapTarget]
        private void OnDirtyValue() => SetIndex(Pref.TargetValue);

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
    public struct UserPrefQualitySliderProps
    {
        public RishString userPrefName;
        public bool autoSave;
    }

    [RishValueType]
    public struct UserPrefQualitySliderState
    {
        public RishString label;
        public int index;
    }
}