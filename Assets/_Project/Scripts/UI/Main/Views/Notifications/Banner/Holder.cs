using System;
using Motion;
using RishUI;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class BannerNotifications
    {
        public partial class Holder : RishElement<HolderProps>, IMountingListener, IPropsListener<HolderProps>
        {
            private CountdownId TimerId { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                TimerId.Stop();
            }

            void IPropsListener<HolderProps>.PropsDidChange(HolderProps? prev)
            {
                if (prev.HasValue && Props.id == prev.Value.id) return;

                TimerId.Stop();
                TimerId = DoMotion.Countdown(3, OnExpiration);
            }
            void IPropsListener<HolderProps>.PropsWillChange() { }

            protected override Element Render() => MotionDiv.Create(
                className: "position-absolute",
                initial: new Initial
                {
                    opacity = 0,
                    translate = new Translate(Length.Percent(-110), 0),
                    bottom = false
                },
                animate: new Target
                {
                    opacity = 1 - Props.position * 0.2f,
                    translate = new Translate(0, 0),
                    bottom = Props.position > 0 ? Props.position * 100 : 0,
                    transition = new Transition
                    {
                        opacity = new Tween
                        {
                            duration = 0.25f,
                            ease = Ease.Quad
                        }
                    }
                },
                exit: new Target
                {
                    opacity = 0,
                    transition = new Transition
                    {
                        opacity = new Tween
                        {
                            duration = 0.2f,
                            ease = Ease.Quad
                        }
                    }
                },
                children: Props.content);

            private void OnExpiration() => Props.onExpiration?.Invoke(Props.id);
        }

        [RishValueType]
        public struct HolderProps
        {
            public Element content;
            public int position;
            public ulong id;

            [IgnoreComparison]
            public Action<ulong> onExpiration;
        }
    }
}