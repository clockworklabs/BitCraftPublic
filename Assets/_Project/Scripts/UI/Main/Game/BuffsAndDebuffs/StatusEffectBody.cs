using System;
using Motion;
using RishUI;
using Roots;

using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class StatusEffectBody : RishElement<StatusEffectBodyProps, StatusEffectBodyState>, IPropsListener
    {
        private TweenAnimationId<float> _timerId;

        void IPropsListener.PropsDidChange()
        {
            if (Props.duration <= 0)
            {
                return;
            }

            var elapsed = ServerTime.CurrentTime / 1000 - Props.startTime;
            var remainingDuration = Mathf.Max(Props.duration - elapsed, 0);
            SetRemainingDuration(remainingDuration);

            _timerId = DoMotion.Tween(GetRemainingDuration, SetRemainingDuration, 0, remainingDuration, Ease.Linear).OnComplete(OnTimerCompleted);
        }

        void IPropsListener.PropsWillChange()
        {
            _timerId.Stop();
        }

        protected override Element Render()
        {
            var elapsedPercentage = State.remainingDuration / Props.duration * 100f;

            return Div.Create(
                className: new ClassName
                {
                    "status-effect-container",
                    "justify-content-center",
                    "align-items-center",
                    "pointer-detection"
                },
                children: new Children
                {
                    Props.context == UIContext.HUD && Props.duration > 0f
                        ? P.Create(
                            className: new ClassName
                            {
                                "status-effect-countdown-text",
                                "position-absolute",
                                "left-50",
                                "translate-x",
                                "text-white",
                                "text-drop-shadow",
                            },
                            text: TimeFormat.Short(State.remainingDuration))
                        : Element.Null,
                    Image.Create(
                        spriteAddress: "UI/buff-large-debuff-background",
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-n1"
                        }),
                    Props.duration > 0f
                        ? Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "m-h1"
                            },
                            children:
                            MotionDiv.Create(
                                initial: new Initial
                                {
                                    top = false,
                                },
                                animate: new Target { top = Length.Percent(100f - elapsedPercentage) },
                                className: new ClassName
                                {
                                    "overflow-hidden",
                                    "absolute-fill",
                                    "justify-content-end"
                                },
                                children: Image.Create(
                                    spriteAddress: "UI/buff-small-debuff-temporal-fill",
                                    className: new ClassName
                                    {
                                        "status-effect-fill",
                                        "m-nh1",
                                        Props.type == StatusEffect.Type.Buff ? "tint-green" : "tint-red"
                                    })))
                        : Image.Create(
                            spriteAddress: "UI/buff-small-debuff-conditional-fill",
                            className: new ClassName
                            {
                                "position-absolute",
                                Props.type == StatusEffect.Type.Buff ? "tint-green" : "tint-red"
                            }),
                    Image.Create(
                        spriteAddress: "UI/buff-small-debuff-stroke",
                        className: new ClassName
                        {
                            "absolute-fill",
                            Props.type == StatusEffect.Type.Buff ? "tint-lime" : "tint-pink"
                        }),
                    Div.Create(
                        className: "text-white",
                        children: Icon.Create(
                            size: 2,
                            symbol: Props.iconName))
                });
        }

        private float GetRemainingDuration() => State.remainingDuration;

        private void OnTimerCompleted() => Props.expiredAction?.Invoke();
    }

    [RishValueType]
    public struct StatusEffectBodyProps
    {
        public UIContext context;
        public StatusEffect.Type type;
        public RishString iconName;
        public int startTime;
        public int duration;

        [IgnoreComparison]
        public Action expiredAction;
    }

    [RishValueType]
    public struct StatusEffectBodyState
    {
        public float remainingDuration;
    }
}