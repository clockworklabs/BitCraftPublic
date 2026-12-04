using System;
using RishUI;
using RishUI.Events;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class Settings : RishElement<SettingsProps, SettingsState>, IMountingListener
        {
            public Settings()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange);
            }

            void IMountingListener.ElementDidMount()
            {
                SetOpacity(UserPrefs.ChatBackgroundOpacity);
                UserPrefs.ChatBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.ChatBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
            }

            protected override Element Render() => Square.Create(
                className: new ClassName
                {
                    "chat-settings",
                    "dark-mode",
                    "text-white",
                    $"tint-wine--{Mathf.RoundToInt(State.opacity * 100)}"
                },
                children: VStack.Create(
                    className: "p-3",
                    gap: 2,
                    children: new Children
                    {
                        H5.Create(text: "Chat Settings"),
                        SettingsControls.Create(
                            autoSave: true,
                            userPrefs: new RishList<RishString>
                            {
                                UserPrefs.ChatTextSize.Name,
                                UserPrefs.ChatScaleMultiplier.Name,
                                UserPrefs.ChatBackgroundOpacity.Name,
                                UserPrefs.UnfocusedChatBackgroundOpacity.Name,
                                UserPrefs.ProfanityFilter.Name,
                                UserPrefs.ChatShowTimestamps.Name,
                                UserPrefs.ChatShowChannelTag.Name,
                                UserPrefs.ChatShowInWorld.Name,
                                UserPrefs.ChatLanguage.Name
                            })
                    }));

            private void OnVisualChange(VisualChangeEvent evt) => OnHeight(Layout.height);
        }

        [RishValueType]
        public struct SettingsProps
        {
            public Action<float> onHeight;
        }

        [RishValueType]
        public struct SettingsState
        {
            public float opacity;
        }
    }
}