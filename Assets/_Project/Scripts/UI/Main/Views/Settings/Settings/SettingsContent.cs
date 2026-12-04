using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent : RishElement<SettingsContentProps>
    {
        public enum Tab
        {
            Gameplay,
            Controls,
            Keybindings,
            Graphics,
            Audio,
            Map,
            Count
        }

        protected override Element Render()
        {
            var tabs = new RishList<LargeTab>();
            for (var i = 0; i < (int)Tab.Count; i++)
            {
                var tab = (Tab)i;

                tabs.Add(tab switch
                {
                    Tab.Gameplay => new LargeTab
                    {
                        label = "Gameplay",
                        icon = SimplifiedIcons.Adjust,
                        content = GameplayScreen.Create(onOverlay: Props.onOverlay),
                    },
                    Tab.Controls => new LargeTab
                    {
                        label = "Controls",
                        icon = SimplifiedIcons.Controls,
                        content = ControlsScreen.Create(onOverlay: Props.onOverlay),
                    },
                    Tab.Keybindings => new LargeTab
                    {
                        label = "Keybinds",
                        icon = SimplifiedIcons.Keybinds,
                        content = KeybindingsScreen.Create(onOverlay: Props.onOverlay),
                    },
                    Tab.Graphics => new LargeTab
                    {
                        label = "Graphics",
                        icon = SimplifiedIcons.Monitor,
                        content = GraphicsScreen.Create(onOverlay: Props.onOverlay),
                    },
                    Tab.Audio => new LargeTab
                    {
                        label = "Audio",
                        icon = SimplifiedIcons.Audio,
                        content = AudioScreen.Create(onOverlay: Props.onOverlay),
                    },
                    Tab.Map => new LargeTab
                    {
                        label = "Map",
                        icon = SimplifiedIcons.Exploration,
                        content = MapScreen.Create(onOverlay: Props.onOverlay),
                    }
                });
            }

            return Div.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    LargeTabsAutoNavigator.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "ml-n4"
                        },
                        tabs: tabs),
                    P.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "left-0",
                            "bottom-0"
                        },
                        mini: true,
                        text: BuildVersion.StaticDisplayString)
                });
        }
    }

    [RishValueType]
    public struct SettingsContentProps
    {
        [IgnoreComparison]
        public Action<ModalOverlay> onOverlay;
    }
}