using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class XPNotifications
    {
        public partial class Notification : RishElement<NotificationProps, NotificationState>, IPropsListener<NotificationProps>, IMountingListener, ICustomUnmountListener
        {
            public enum Type { FullHUD, CompressedHUD, NameTag }

            void IPropsListener<NotificationProps>.PropsDidChange(NotificationProps? prev)
            {
                if (prev.HasValue || Props.type == Type.NameTag) return;
                SetOpacity(UserPrefs.XPNotificationBackgroundOpacity);
                PopupEvents.RaiseOpenEvent(PopupType.GainedXPNotification);
            }
            void IPropsListener<NotificationProps>.PropsWillChange() { }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.XPNotificationBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.XPNotificationBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
            }

            void ICustomUnmountListener.UnmountRequested()
            {
                if (Props.type != Type.NameTag)
                {
                    PopupEvents.RaiseCloseEvent(PopupType.GainedXPNotification);
                }

                CanUnmount();
            }
            void ICustomUnmountListener.Unmounted() { }

            protected override Element Render()
            {
                if (!SkillDesc.TryGet(Props.skillId, out var skill)) return Element.Null;

                var value = Props.targetValue;
                var level = ExperienceStack.LevelForExperience(value);
                var max = ExperienceStack.ExperienceForLevel(level + 1);

                var icon = Icon.Create(
                    size: Props.type == Type.NameTag ? 3 : 5,
                    symbol: skill.IconAssetName,
                    outlineClassName: "text-azure",
                    showOutline: Props.type == Type.NameTag);
                var currentLevel = H5.Create(
                    text: $"{level}",
                    outlineClassName: "text-azure",
                    showOutline: Props.type == Type.NameTag);

                var min = ExperienceStack.ExperienceForLevel(level);
                var atMaxLevel = level == ExperienceStack.MaxLevel;
                var progressBar = XPProgressBar.Create(
                    key: (ulong)level,
                    type: Props.type,
                    startValue: atMaxLevel ? 1f : Mathf.Max(0, Props.startValue - min) / (float)(max - min),
                    targetValue: atMaxLevel ? 1f : (value - min) / (float)(max - min));

                var content = Props.type == Type.NameTag
                    ? HStack.Create(
                        className: "align-items-center",
                        gap: 1,
                        children: new Children
                        {
                            icon,
                            progressBar,
                            currentLevel
                        })
                    : Square.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "p-2",
                            $"tint-wine--{Mathf.RoundToInt(State.opacity * 100)}",
                            "text-white",
                            "pointer-detection"
                        },
                        radius: 3,
                        children: VStack.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "align-items-center"
                            },
                            gap: Props.type == Type.CompressedHUD ? 0 : 2,
                            children: new Children
                            {
                                progressBar,
                                VStack.Create(
                                    className: "align-items-center",
                                    gap: 1,
                                    children: new Children
                                    {
                                        icon,
                                        currentLevel
                                    })
                            }));

                var container = Div.Create(
                    attributes: Props.attributes,
                    children: MotionDiv.Create(
                        className: "flex-grow-1",
                        initial: new Initial { opacity = 0 },
                        animate: new Target
                        {
                            opacity = 1,
                            transition = new Transition(new Tween { duration = 0.15f, ease = Ease.Quad })
                        },
                        exit: new Target { opacity = 0 },
                        children: content));

                if (Props.type == Type.NameTag)
                {
                    return container;
                }

                return SmallTooltip.Create(
                    anchor: TooltipAnchor.Bottom,
                    tooltipContent: VStack.Create(
                        gap: 1,
                        children: new Children {
                            H6.Create(text: $"{skill.Name} - Lvl. {level}"),
                            P.Create(key: 1, text: $"{value}/{max}"),
                            P.Create(key: 2, text: $"{max - value} EXP to Lvl. {level + 1}")
                        }),
                    content: container);
            }
        }

        [RishValueType]
        public struct NotificationProps
        {
            [Expand]
            public VisualAttributes attributes;

            public int skillId;
            public int startValue;
            public int targetValue;
            public Notification.Type type;
        }

        [RishValueType]
        public struct NotificationState
        {
            public float opacity;
        }
    }
}