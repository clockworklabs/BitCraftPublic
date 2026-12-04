using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class ComplexDropContainer : RishElement<ComplexDropContainerProps, ComplexDropContainerState>, IPropsListener
    {
        private TweenAnimationId<float> _timerId;

        void IPropsListener.PropsDidChange()
        {
            _timerId.Stop();

            var duration = GetAmountDurationMs();
            if (duration <= 0)
            {
                return;
            }

            var elapsed = ServerTime.CurrentTime - Props.startTime;

            var remainingDuration = Mathf.Max((duration - elapsed) / 1000, 0);
            SetRemainingDuration(remainingDuration);

            _timerId = DoMotion.Tween(GetRemainingDuration, SetRemainingDuration, 0, remainingDuration, Ease.Linear).OnComplete(OnTimerCompleted);
        }

        void IPropsListener.PropsWillChange()
        {
            _timerId.Stop();
        }

        protected override Element Render()
        {
            return DropContainer.Create(
                title: Props.title,
                spriteAddress: Props.spriteAddress,
                imageClassName: Props.imageClassName,
                containerClassName: Props.containerClassName,
                content: CreateContent(),
                disabled: Props.disabled,
                canDrop: Props.canDrop,
                onDrop: Props.onDrop);
        }

        [RequiresManagedContext]
        private Element CreateContent()
        {
            var tickSecs = ParametersDesc.Values.BuildingDecayTickMillis / 1000;
            var ticks = (ParametersDesc.Values.CoOwnerTakeOwnershipSupplyTime + tickSecs - 1) / tickSecs;
            var takeOwnershipThreshold = Props.decay * ticks;

            return VStack.Create(
                gap: 3,
                children: new Children
                {
                    Roots.Div.Create(
                        children: new Children
                        {
                            //payment progress
                            EffortProgressBar.Create(
                                className: "w-100",
                                value: Props.value,
                                total: Props.maxValue,
                                color: Props.value <= takeOwnershipThreshold ? ProgressBar.Color.Red : ProgressBar.Color.Blue),
                            Roots.Div.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "bg-red"
                                },
                                style: new Style
                                {
                                    left = Length.Percent((float)takeOwnershipThreshold / Props.maxValue * 100),
                                    width = 8,
                                    height = Length.Percent(100),
                                }
                            )
                        }),

                    //time remaining
                    VStack.Create(
                        gap: 2,
                        className: new ClassName
                        {
                            "w-100",
                            "align-items-center",
                            "text-center"
                        },
                        children: new Children
                        {
                            H4.Create(
                                className: new ClassName
                                {
                                    "themed",
                                    "text-azure"
                                },
                                text: TimeFormat.Long(GetRemainingDuration())),
                            P.Create(text: Props.remainingInfoText),
                            H6.Create(className: "text-red", text: Props.takeOwnershipText)
                        }),

                    //divider
                    Props.dividerSpriteAddress.IsEmpty
                        ? FlexibleRTL.Create(className: "w-100")
                        : Image.Create(
                            className: new ClassName
                            {
                                "themed",
                                "tint-wine--2"
                            },
                            spriteAddress: Props.dividerSpriteAddress),

                    //instructions
                    P.Create(
                        className: "text-center",
                        text: Props.dropInstructions,
                        enableRichText: true)
                });
        }

        private float GetRemainingDuration()
        {
            return State.remainingDuration;
        }

        private void OnTimerCompleted()
        {
            //todo?
        }

        private long GetAmountDurationMs()
        {
            return GetAmountDuration(Props.value, Props.decay, Props.decayTickInSeconds, Props.nextTickInSeconds) * 1000;
        }

        public static long GetAmountDuration(float quantity, float decay, float decayTickInSeconds, float nextTickInSeconds)
        {
            if (quantity == 0f)
            {
                return 0;
            }

            var endsIn = (int)(nextTickInSeconds + Mathf.Floor(quantity / decay) * decayTickInSeconds);
            return endsIn;
        }

        public static int NextDailyTick(float timeOfDayCollection)
        {
            // Daily collections happen at specific times. If we have 2 days worth of supplies, we need to print 1 day + the hours left to the next daily tick
            if (!(timeOfDayCollection >= 0f)) return 0;
            const int secondsInADay = 86400;

            var now = (int)(ServerTime.CurrentTime / 1000);
            var startOfDay = now / secondsInADay * secondsInADay;
            var nextCollection = startOfDay + (int)(timeOfDayCollection * 60 * 60);
            if (nextCollection < now)
            {
                nextCollection += secondsInADay;
            }

            return nextCollection - now;
        }
    }

    [RishValueType]
    public struct ComplexDropContainerProps
    {
        public RishString title;
        public RishString spriteAddress;

        [IgnoreComparison] public Action<UIPocketKey> onDrop;
        [IgnoreComparison] public Predicate<UIPocketKey> canDrop;

        public int value;
        public int maxValue;
        public int decay;
        public float decayTickInSeconds;
        public float nextTickInSeconds;
        public long startTime;
        public RishString dividerSpriteAddress;

        public RishString dropInstructions;
        public RishString remainingInfoText;
        public RishString takeOwnershipText;

        public ClassName containerClassName;
        public ClassName imageClassName;
        public bool disabled;
    }

    [RishValueType]
    public struct ComplexDropContainerState
    {
        public float remainingDuration;
    }
}