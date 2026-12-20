using System;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class XPDrops
    {
        public partial class XPDrop : RishElement<XPDropProps>, IMountingListener
        {
            private CountdownId TimerId { get; set; }
            private bool IsDiscarded { get; set; }
            private VisualElement DiscardedVisual { get; set; }
            private UnityEngine.UIElements.StyleEnum<DisplayStyle> OriginalDisplay { get; set; }

            void IMountingListener.ElementDidMount()
            {
                TimerId = DoMotion.Countdown(3, Sappy.OnExpiration);
                BackgroundModeManager.Toggled += OnBackgroundModeToggled;
                OnBackgroundModeToggled(BackgroundModeManager.IsEnabled);
            }
            void IMountingListener.ElementWillUnmount()
            {
                TimerId.Stop();
                BackgroundModeManager.Toggled -= OnBackgroundModeToggled;

                // The visual has been detached by now; restore its style before it is reused from the pool.
                if (DiscardedVisual != null)
                {
                    DiscardedVisual.style.display = OriginalDisplay;
                    DiscardedVisual = null;
                }
                IsDiscarded = false;
            }

            private void OnBackgroundModeToggled(bool isEnabled)
            {
                if (!isEnabled || IsDiscarded) return;

                IsDiscarded = true;
                TimerId.Stop();

                // Dirtying alone cannot hide an existing visual while world-space UI steps are paused.
                DiscardedVisual = GetVisualChild();
                if (DiscardedVisual != null)
                {
                    OriginalDisplay = DiscardedVisual.style.display;
                    DiscardedVisual.style.display = DisplayStyle.None;
                }
                Dirty();
            }

            [SapTarget]
            private void OnExpiration() => Props.onExpiration?.Invoke(Props.id);

            protected override Element Render() => IsDiscarded ? Element.Null : MotionDiv.Create(
                className: new ClassName
                {
                    "position-absolute",
                    "translate-x"
                },
                initial: new Initial
                {
                    opacity = 0,
                    bottom = false
                },
                animate: new Target
                {
                    opacity = Props.position >= 5 ? 0 : 1,
                    bottom = 56 * Props.position,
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
                children: HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        Icon.Create(
                            size: 3,
                            symbol: Props.icon,
                            outlineClassName: "text-azure",
                            showOutline: true),
                        H5.Create(
                            text: $"{{0}} EXP|~{Props.value}",
                            outlineClassName: "text-azure",
                            showOutline: true)
                    }));
        }

        [RishValueType]
        public struct XPDropProps
        {
            public int position;
            public RishString icon;
            public int value;

            public Action<ulong> onExpiration;
            public ulong id;
        }
    }
}
