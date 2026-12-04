using Motion;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ThemedContainer : RishElement<ThemedContainerProps, ThemedContainerState>, IMountingListener
    {
        private CountdownId TransitioningCountdown { get; set; }

        void IMountingListener.ElementDidMount()
        {
            UserPrefs.UITheme.ValueChanged += UITheme_OnValueChanged;
            UserPrefs.UIFontSizePreset.ValueChanged += UIFontSizePreset_OnValueChanged;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.UITheme.ValueChanged -= UITheme_OnValueChanged;
            UserPrefs.UIFontSizePreset.ValueChanged -= UIFontSizePreset_OnValueChanged;
        }

        protected override Element Render() => DefaultLanguageContext.Create(
            name: Props.attributes.name,
            className: Props.attributes.className + new ClassName
            {
                Props.forceDarkMode || State.darkMode ? "dark-mode" : string.Empty,
                State.fontSizePreset switch
                {
                    UserPrefs.UIFontSizePresetOption.Default => "font-size-default",
                    UserPrefs.UIFontSizePresetOption.Large => "font-size-large",
                    UserPrefs.UIFontSizePresetOption.ExtraLarge => "font-size-extra-large",
                    _ => string.Empty
                },
                State.transitioning ? "transitioning" : string.Empty,
            },
            style: Props.attributes.style,
            children: Props.children);

        public static void SwapTheme()
        {
            UserPrefs.UITheme.TargetValue = (int)(UserPrefs.UITheme == UserPrefs.UIThemeOption.Dark ? UserPrefs.UIThemeOption.Light : UserPrefs.UIThemeOption.Dark);
            UserPrefs.UITheme.Apply();
            PlayerPrefs.Save();
        }

        private void UITheme_OnValueChanged(UserPrefs.UIThemeOption newValue)
        {
            SetDarkMode(newValue == UserPrefs.UIThemeOption.Dark);
            SetTransitioning(true);

            TransitioningCountdown.Stop();
            TransitioningCountdown = DoMotion.Countdown(0.35f, FinishTransition);
        }

        private void UIFontSizePreset_OnValueChanged(UserPrefs.UIFontSizePresetOption newValue) => SetFontSizePreset(newValue);

        private void FinishTransition() => SetTransitioning(false);
    }

    [RishValueType]
    public struct ThemedContainerProps
    {
        [Expand]
        public VisualAttributes attributes;
        public bool forceDarkMode;
        public Children children;
    }

    [RishValueType]
    public struct ThemedContainerState
    {
        public bool darkMode;
        public UserPrefs.UIFontSizePresetOption fontSizePreset;
        public bool transitioning;

        [Default]
        private static ThemedContainerState Default => new()
        {
            darkMode = UserPrefs.UITheme == UserPrefs.UIThemeOption.Dark,
            fontSizePreset = UserPrefs.UIFontSizePreset
        };
    }
}