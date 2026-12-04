using Motion;
using RishUI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class ActionsRow : RishElement<ActionsRowProps, ActionsRowState>, IPropsListener<ActionsRowProps>, IMountingListener
        {
            private SpringAnimationId<float> Animation { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                Animation.Stop();
            }

            void IPropsListener<ActionsRowProps>.PropsDidChange(ActionsRowProps? prev)
            {
                if (Props.prevIndex == Props.index || (prev.HasValue && prev.Value.index == Props.index)) return;

                Animation.Stop();
                SetT(0);
                Animation = DoMotion.Spring(() => State.t, SappyState.SetT, 1).SetSpring(Spring);
            }
            void IPropsListener<ActionsRowProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var visibleIndex = (byte)(State.t <= 0.8f ? Props.prevIndex : Props.index);

                var children = new Children();
                for (var i = 0; i < SlotsCount; i++)
                {
                    children.Add(ActionPocket.Create(
                        key: (ulong)i,
                        locked: Props.locked,
                        drawerIndex: visibleIndex,
                        slotIndex: (byte)i));
                }

                var t = 1 - Mathf.Abs(State.t - 0.5f) / 0.5f;
                if (!((Props.index < Props.prevIndex && Props.prevIndex - Props.index == 1) || Props.index - Props.prevIndex > 1))
                {
                    t = -t;
                }

                return HStack.Create(
                    key: visibleIndex,
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "justify-content-between"
                    },
                    style: new Style
                    {
                        translate = new Translate(0, 40 * t),
                    },
                    children: children);
            }
        }

        [RishValueType]
        public struct ActionsRowProps
        {
            public bool locked;
            public int prevIndex;
            public int index;
        }

        [RishValueType]
        public struct ActionsRowState
        {
            public float t;
        }
    }
}