using System;
using Motion;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class LootNotifications
    {
        public partial class Holder : RishElement<HolderProps>, IMountingListener, IPropsListener<HolderProps>
        {
            private CountdownId TimerId { get; set; }

            private bool Paused { get; set; }

            public Holder()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
            }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                TimerId.Stop();
                Paused = false;
            }

            void IPropsListener<HolderProps>.PropsDidChange(HolderProps? prev)
            {
                bool mustRestartCountdown;
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (Props.position == prevValue.position)
                    {
                        mustRestartCountdown = true;
                    }
                    else
                    {
                        Resume(prevValue.position);
                        mustRestartCountdown = false;
                    }
                }
                else
                {
                    mustRestartCountdown = true;
                }

                if (mustRestartCountdown)
                {
                    TimerId.Stop();
                    TimerId = DoMotion.Countdown(3, Sappy.OnExpiration);

                    if (Paused)
                    {
                        TimerId.Pause();
                    }
                }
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
                    opacity = Props.position >= 5 ? 0 : 1,
                    translate = new Translate(0, 0),
                    bottom = Props.position > 0 ? Props.offset : 0,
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

            [SapTarget]
            private void OnExpiration() => OnExpiration(Props.id);

            private void OnHoverStart(HoverStartEvent evt) => Pause();
            private void OnHoverEnd(HoverEndEvent evt) => Resume();

            private void Pause()
            {
                if (Paused) return;
                Paused = true;
                TimerId.Pause();

                OnPositionReserved(Props.position);
            }
            private void Resume() => Resume(Props.position);
            private void Resume(int index)
            {
                if (!Paused) return;
                Paused = false;
                TimerId.Play();

                OnPositionFreed(index);
            }
        }

        [RishValueType]
        public struct HolderProps
        {
            public Element content;
            public int position;
            public float offset;
            public ulong id;

            [IgnoreComparison]
            public Action<ulong> onExpiration;
            [IgnoreComparison]
            public Action<int> onPositionReserved;
            [IgnoreComparison]
            public Action<int> onPositionFreed;
        }
    }
}