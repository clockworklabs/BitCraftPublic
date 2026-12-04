using BitCraft.Internationalization;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ChatBubbles
    {
        public partial class Bubble : RishElement<BubbleProps, BubbleState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                UserPrefs.OnUserPrefsChanged += OnUserPrefs;
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.OnUserPrefsChanged -= OnUserPrefs;
            }

            protected override Element Render() => WorldSpaceElement.Create(
                depthDistance: Props.isLocalPlayer
                    ? null
                    : State.maxDistance,
                depthPower: Props.isLocalPlayer
                    ? null
                    : State.depthPower,
                offset: Props.worldPosition,
                noAnimation: Props.noAnimation,
                inScreen: new AnchoredElement
                {
                    anchor = Anchor.Bottom,
                    element = SmallTooltip.Tooltip.Create(
                        tooltipContent: Label.Create(
                            className: "chat-bubble",
                            text: Props.skipI18N ? Props.message : I18N.Get(Props.message),
                            displayTooltipWhenElided: true,
                            tooltip: Props.message),
                        showTip: true,
                        anchor: TooltipAnchor.Top)
                });

            private void OnUserPrefs()
            {
                SetMaxDistance(UserPrefs.NameTagsMaxDistance);
                SetDepthPower(UserPrefs.NameTagsDepth);
            }
        }

        [RishValueType]
        public struct BubbleProps
        {
            public Vector3 worldPosition;
            public RishString message;
            public bool isLocalPlayer;
            public bool skipI18N;
            public bool noAnimation;
        }

        [RishValueType]
        public struct BubbleState
        {
            public float maxDistance;
            public float depthPower;

            [Default]
            private static BubbleState Default => new()
            {
                maxDistance = UserPrefs.NameTagsMaxDistance,
                depthPower = UserPrefs.NameTagsDepth,
            };
        }
    }
}