using System;
using Motion;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class Holder : RishElement<HolderProps>, IPropsListener
        {
            private CountdownId TimerId { get; set; }

            public Holder()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
            }

            public void PropsDidChange()
            {
                TimerId.Stop();
                TimerId = DoMotion.Countdown(3, Sappy.OnExpiration);
            }

            public void PropsWillChange()
            {
                TimerId.Stop();
            }

            protected override Element Render()
            {
                return MotionDiv.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "recipe-notifications"
                    },
                    initial: new Initial
                    {
                        opacity = 0,
                        translate = new Translate(Length.Percent(-110), 0)
                    },
                    animate: new Target
                    {
                        opacity = 1,
                        translate = new Translate(0, 0),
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
            }

            [SapTarget]
            private void OnExpiration() => Props.onExpiration?.Invoke();

            private void OnHoverStart(HoverStartEvent evt) => TimerId.Pause();
            private void OnHoverEnd(HoverEndEvent evt) => TimerId.Play();

        }

        [RishValueType]
        public struct HolderProps
        {
            public Element content;

            [IgnoreComparison]
            public Action onExpiration;
        }
    }
}