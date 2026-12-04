using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefFloatSlider : RishElement<UserPrefFloatSliderProps, UserPrefFloatSliderState>, IPropsListener
    {
        private UserPrefFloat Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefFloat;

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
                            NumericFloatInput.Create(
                                className: "settings-numeric-input",
                                value: State.value,
                                range: Pref.Range,
                                onChange: Sappy.OnChanged),
                            Slider.Create(
                                className: new ClassName
                                {
                                    "settings-slider",
                                    "mx-3"
                                },
                                value: State.value,
                                range: Pref.Range,
                                step: Pref.Range.HasValue ? Pref.Step > 0 ? Pref.Step : (Pref.Range.Value.y - Pref.Range.Value.x) / 10f : 0f,
                                action: Sappy.OnChanged)
                        }),
                })
            : Element.Null;

        [SapTarget]
        private void OnDirtyValue() => SetValue(Pref.TargetValue);

        [SapTarget]
        private void SetLabel(string v) => SetLabel((RishString)v);

        [SapTarget]
        private void OnChanged(float value)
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
    public struct UserPrefFloatSliderProps
    {
        public RishString userPrefName;
        public bool autoSave;
    }

    [RishValueType]
    public struct UserPrefFloatSliderState
    {
        public RishString label;
        public float value;
    }
}