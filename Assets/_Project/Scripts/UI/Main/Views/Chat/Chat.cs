using System;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        private const string PreferredWidthKey = "ChatArea_PreferredWidth";
        private const string PreferredHeightKey = "ChatArea_PreferredHeight";

        public partial class Chat : RishElement<ChatProps, ChatState>, IMountingListener
        {
            private const int MinWidth = 800;
            private const int MinHeight = 400;

            private int MaxWidth => Mathf.FloorToInt(((2160 / State.uiScale * (Screen.width / (float)Screen.height) - 1388) * 0.5f - 64) / State.chatScaleMultiplier);
            private int MaxHeight => Mathf.FloorToInt((2160 / State.uiScale - 176 - Props.settingsHeight) / State.chatScaleMultiplier);

            private CountdownId PersistSizeCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.UIScale.ValueChanged += SappyState.SetUiScale;
                UserPrefs.ChatScaleMultiplier.ValueChanged += Sappy.ChatScaleMultiplier_ValueChanged;
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.UIScale.ValueChanged -= SappyState.SetUiScale;
                UserPrefs.ChatScaleMultiplier.ValueChanged -= Sappy.ChatScaleMultiplier_ValueChanged;

                PersistSizeCountdown.Stop();
            }

            protected override Element Render()
            {
                var children = new Children
                {
                    TabNavigator.Create(
                        index: State.index,
                        screens: new Children
                        {
                            ChatTab.Create(
                                index: 0,
                                focused: Props.focused,
                                onSettings: SappyProps.OnSettings,
                                onTabSettings: SappyProps.OnTabSettings,
                                onResize: Sappy.OnResize),
                            ChatTab.Create(
                                index: 1,
                                focused: Props.focused,
                                onSettings: SappyProps.OnSettings,
                                onTabSettings: SappyProps.OnTabSettings,
                                onResize: Sappy.OnResize),
                            ChatTab.Create(
                                index: 2,
                                focused: Props.focused,
                                onSettings: SappyProps.OnSettings,
                                onTabSettings: SappyProps.OnTabSettings,
                                onResize: Sappy.OnResize)
                        },
                        onNavigation: Sappy.OnNavigation)
                };

                var width = Mathf.Min(State.size.x, MaxWidth);
                var height = Mathf.Min(State.size.y, MaxHeight);

                if (Mathf.Approximately(State.chatScaleMultiplier, 1))
                {
                    Div.Create(
                        style: new Style
                        {
                            minWidth = width,
                            maxWidth = width,
                            width = width,
                            minHeight = height,
                            maxHeight = height,
                            height = height,
                        },
                        children: children);
                }

                var scaledWidth = width * State.chatScaleMultiplier;
                var scaledHeight = height * State.chatScaleMultiplier;

                return Div.Create(
                    className: "justify-content-end",
                    style: new Style
                    {
                        minWidth = scaledWidth,
                        maxWidth = scaledWidth,
                        width = scaledWidth,
                        minHeight = scaledHeight,
                        maxHeight = scaledHeight,
                        height = scaledHeight,
                    },
                    children: Div.Create(
                        style: new Style
                        {
                            minWidth = width,
                            maxWidth = width,
                            width = width,
                            minHeight = height,
                            maxHeight = height,
                            height = height,
                            scale = State.chatScaleMultiplier,
                            transformOrigin = new TransformOrigin(0, Length.Percent(100)),
                        },
                        children: children));
            }

            [SapTarget]
            private void OnResize(Vector2 delta)
            {
                var scale = 1 / State.chatScaleMultiplier;
                var width = Mathf.Clamp(State.size.x + delta.x * scale, MinWidth, MaxWidth);
                var height = Mathf.Clamp(State.size.y + delta.y * scale, MinHeight, MaxHeight);

                SetSize(new Vector2Int(Mathf.RoundToInt(width), Mathf.RoundToInt(height)));

                PersistSizeCountdown.Stop();
                PersistSizeCountdown = DoMotion.Countdown(2, Sappy.PersistSize);
            }

            [SapTarget]
            private void OnNavigation(int v)
            {
                OnTabSettings(-1);
                SetIndex(v);
                GlobalState.SelectedTabIndex = v;
            }

            [SapTarget]
            private void ChatScaleMultiplier_ValueChanged(float value)
            {
                var width = Mathf.Min(State.size.x, MaxWidth);
                var height = Mathf.Min(State.size.y, MaxHeight);
                var size = new Vector2(width, height) * (State.chatScaleMultiplier / value);
                SetChatScaleMultiplier(value);
                SetSize(new Vector2Int(Mathf.FloorToInt(size.x), Mathf.FloorToInt(size.y)));
            }

            [SapTarget]
            private void PersistSize()
            {
                PlayerPrefs.SetInt(PreferredWidthKey, State.size.x);
                PlayerPrefs.SetInt(PreferredHeightKey, State.size.y);
                PlayerPrefs.Save();
            }
        }

        [RishValueType]
        public struct ChatProps
        {
            public bool focused;
            public float settingsHeight;

            public Action onSettings;
            public Action<int> onTabSettings;
        }

        [RishValueType]
        public struct ChatState
        {
            public Vector2Int size;
            public int index;
            public float uiScale;
            public float chatScaleMultiplier;

            [Default]
            private static ChatState Default => new()
            {
                size = new Vector2Int(PlayerPrefs.GetInt(PreferredWidthKey, 935), PlayerPrefs.GetInt(PreferredHeightKey, 480)),
                index = GlobalState.SelectedTabIndex,
                uiScale = UserPrefs.UIScale,
                chatScaleMultiplier = UserPrefs.ChatScaleMultiplier,
            };
        }
    }
}