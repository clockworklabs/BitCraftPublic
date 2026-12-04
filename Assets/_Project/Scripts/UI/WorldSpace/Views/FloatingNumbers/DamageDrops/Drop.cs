using System;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DamageDrops
    {
        public partial class Drop : RishElement<DropProps, DropState>
        {
            public enum Color { Green, Red, Orange, Blue, Yellow }
            public enum Status { Intro, Outro }

            protected override Element Render()
            {
                var className = Props.color switch
                {
                    Color.Green => "text-lime",
                    Color.Red => "text-pink",
                    Color.Orange => Props.crit ? "text-sand" : "text-white",
                    Color.Blue => Props.crit ? "text-cloud" : "text-white",
                    Color.Yellow => "text-white"
                };
                var outlineClassName = Props.color switch
                {
                    Color.Green => "text-mint",
                    Color.Red => "text-maroon",
                    Color.Orange => "text-butter",
                    Color.Blue => "text-azure",
                    Color.Yellow => "text-yellow"
                };

                var intro = State.status == Status.Intro;

                return WorldSpaceElement.Create(
                    hexTile: Props.hexTile,
                    offset: Props.offset + Vector3.up * 4,
                    noAnimation: true,
                    inScreen: new AnchoredElement
                    {
                        anchor = Anchor.Bottom,
                        element = MotionDiv.Create(
                            initial: new Initial
                            {
                                translate = new Translate(0, 0),
                                opacity = false,
                                rotate = Props.crit ? -20 : 0,
                                scale = Props.crit ? Vector3.one * 3 : Vector3.one
                            },
                            animate: new Target
                            {
                                translate = new Translate(0, intro ? -25 : -100),
                                opacity = intro ? 1 : 0,
                                rotate = 0,
                                scale = Vector3.one,
                                transition = new Transition
                                {
                                    all = new TransitionDetails(Props.crit || intro ? Spring.Fast : Spring.Default)
                                    {
                                        delay = Props.crit && !intro ? 1 : 0
                                    }
                                }
                            },
                            onAnimateComplete: Sappy.OnAnimated,
                            children: Props.crit
                                ? H3.Create(
                                    className: className,
                                    text: Props.text,
                                    outlineClassName: outlineClassName,
                                    showOutline: true)
                                : H4.Create(
                                    className: className,
                                    text: Props.text,
                                    outlineClassName: outlineClassName,
                                    showOutline: true))
                    });
            }

            [SapTarget]
            private void OnAnimated()
            {
                if (!IsMounted)
                {
                    return;
                }

                if (State.status == Status.Intro)
                {
                    SetStatus(Status.Outro);
                    return;
                }

                Props.onCompletion?.Invoke(Props.id);
            }
        }

        public struct DropDetails
        {
            public RishString text;
            public Drop.Color color;
            public bool crit;
        }

        [RishValueType]
        public struct DropProps
        {
            public ulong id;
            public DropDetails details;
            public SmallHexTile? hexTile;
            public Vector3 offset;

            [IgnoreComparison]
            public Action<ulong> onCompletion;

            public RishString text => details.text;
            public Drop.Color color => details.color;
            public bool crit => details.crit;
        }

        [RishValueType]
        public struct DropState
        {
            public Drop.Status status;
        }
    }
}