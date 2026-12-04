using System;
using Motion;
using RishUI;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class StackedDiv
    {
        public partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => MotionDiv.Create(
                className: new ClassName
                {
                    "position-absolute",
                    "top-0",
                    "bottom-0"
                },
                initial: new Initial
                {
                    left = Length.Percent(Props.initialSide * 100),
                    right = Length.Percent(Props.initialSide * -100)
                },
                animate: new Target
                {
                    left = Length.Percent(Props.side * 100),
                    right = Length.Percent(Props.side * -100),
                    transition = new Transition(Spring.Fast)
                },
                onAnimateComplete: OnAnimated,
                children: Props.children);

            private void OnAnimated()
            {
                if (Props.side == 0)
                {
                    Props.onEnter?.Invoke(Props.elementKey);
                }
                else
                {
                    Props.onExit?.Invoke(Props.elementKey);
                }
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong elementKey;
            public int layer;
            public int initialSide;
            public int side;
            public Children children;
            [IgnoreComparison]
            public Action<ulong> onEnter;
            [IgnoreComparison]
            public Action<ulong> onExit;

            public ContentProps(ContentProps other)
            {
                elementKey = other.elementKey;
                layer = other.layer;
                initialSide = other.initialSide;
                side = other.side;
                children = other.children;
                onEnter = other.onEnter;
                onExit = other.onExit;
            }
        }
    }
}