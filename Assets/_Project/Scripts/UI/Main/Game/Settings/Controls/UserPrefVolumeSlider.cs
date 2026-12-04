using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class UserPrefVolumeSlider : RishElement<UserPrefVolumeSliderProps, UserPrefVolumeSliderState>, IPropsListener
    {
        private UserPrefInt Pref { get; set; }

        void IPropsListener.PropsDidChange()
        {
            Pref = UserPrefs.Get(Props.userPrefName) as UserPrefInt;

            if (Pref == null) return;

            Pref.OnNewLabel += Sappy.SetLabel;
            Pref.ValueChanged += SappyState.SetVolume;
            Pref.OnDirty += Sappy.OnDirtyValue;

            SetLabel(Pref.Label);
            OnDirtyValue();
        }

        void IPropsListener.PropsWillChange()
        {
            if (Pref == null) return;

            Pref.OnNewLabel -= Sappy.SetLabel;
            Pref.ValueChanged -= SappyState.SetVolume;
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
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                icon: State.volume < 0 ? BasicIcons.Mute : BasicIcons.Sound,
                                action: ToggleMute),
                            HStack.Create(
                                className: "align-items-center",
                                children: new Children
                                {
                                    NumericInput.Create(
                                        className: "settings-numeric-input",
                                        value: Mathf.Abs(State.volume),
                                        range: new Vector2Int(0, 100),
                                        onChange: OnVolumeChanged),
                                    Slider.Create(
                                        className: new ClassName
                                        {
                                            "settings-slider",
                                            "mx-3"
                                        },
                                        value: Mathf.Abs(State.volume),
                                        range: new Vector2Int(0, 100),
                                        step: 1,
                                        isInteger: true,
                                        action: OnVolumeChanged)
                                })
                        })
                })
            : Element.Null;

        [SapTarget]
        private void OnDirtyValue() => SetVolume(Pref.TargetValue);

        [SapTarget]
        private void SetLabel(string v) => SetLabel((RishString)v);

        private void OnVolumeChanged(float value) => OnVolumeChanged((int)value);

        private void OnVolumeChanged(int value)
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

        private void ToggleMute() => OnVolumeChanged(-State.volume);
    }

    [RishValueType]
    public struct UserPrefVolumeSliderProps
    {
        public RishString userPrefName;
        public bool autoSave;
    }

    [RishValueType]
    public struct UserPrefVolumeSliderState
    {
        public RishString label;
        public int volume;
    }
}