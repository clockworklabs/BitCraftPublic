using System;
using RishUI;
using RishUI.Events;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class TabSettings : RishElement<TabSettingsProps, TabSettingsState>, IPropsListener, IMountingListener
        {
            private UserPrefChatTab TabPrefs { get; set; }

            public TabSettings()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange);
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.ChatBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.ChatBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
            }

            void IPropsListener.PropsDidChange()
            {
                SetOpacity(UserPrefs.ChatBackgroundOpacity);
                TabPrefs = UserPrefs.GetChatTab(Props.tabIndex);
                if (TabPrefs != null)
                {
                    TabPrefs.OnFiltersChange += Dirty;
                }
            }

            void IPropsListener.PropsWillChange()
            {
                if (TabPrefs != null)
                {
                    TabPrefs.OnFiltersChange -= Dirty;
                }

                TabPrefs = null;
            }

            protected override Element Render()
            {
                var userPrefs = new RishList<RishString>
                {
                    TabPrefs.Name.Name,
                    TabPrefs.Local.Name,
                    TabPrefs.General.Name,
                    TabPrefs.LookingForGroup.Name,
                    TabPrefs.Trade.Name,
                    TabPrefs.System.Name,
                    TabPrefs.Whisper.Name
                };
                foreach (var channelPref in TabPrefs.AllChannels)
                {
                    userPrefs.Add(channelPref.Name);
                }

                return Square.Create(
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
                            H5.Create(text: "Tab Settings"),
                            SettingsControls.Create(
                                autoSave: true,
                                userPrefs: userPrefs)
                        }));
            }

            private void OnVisualChange(VisualChangeEvent evt) => OnHeight(Layout.height);
        }

        [RishValueType]
        public struct TabSettingsProps
        {
            public int tabIndex;
            public Action<float> onHeight;
        }

        [RishValueType]
        public struct TabSettingsState
        {
            public float opacity;
        }
    }
}