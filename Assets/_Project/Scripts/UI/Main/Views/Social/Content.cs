using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>
        {
            protected override Element Render() => State.inspection.IsValid
                ? Div.Create(
                    className: "flex-grow-1",
                    children: State.inspection)
                : SmallTabsNavigator.Create(
                        className: "flex-grow-1",
                        gap: 3,
                        index: State.tabIndex,
                        onNavigation: SappyState.SetTabIndex,
                        tabs: new RishList<SmallTab>
                        {
                            new()
                            {
                                title = "Friends",
                                content = Friends.Create(onOverlay: SappyProps.OnOverlay)
                            },
                            new()
                            {
                                title = "Channels",
                                content = Channels.Create(onInspection: SappyState.SetInspection, onOverlay: SappyProps.OnOverlay)
                            },
                            new()
                            {
                                title = "Mutes",
                                content = Mutes.Create()
                            }
                        });
        }

        [RishValueType]
        public struct ContentProps
        {
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct ContentState
        {
            public int tabIndex;
            public Element inspection;
        }
    }
}