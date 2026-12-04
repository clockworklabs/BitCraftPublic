using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class RentalTerminalBeingEvictedView : RishElement<RentalTerminalBeingEvictedViewProps, RentalTerminalBeingEvictedViewState>, IManualState, IPropsListener
    {
        private TweenAnimationId<float> _timerId;

        void IManualState.Restart() => _timerId.Stop();

        void IPropsListener.PropsDidChange()
        {
            _timerId.Stop();

            if (Props.duration <= 0)
            {
                return;
            }

            var elapsed = ServerTime.CurrentTime - Props.startTime;

            var remainingDuration = Mathf.Max((Props.duration - elapsed) / 1000, 0);
            SetRemainingDuration(remainingDuration);

            _timerId = DoMotion.Tween(GetRemainingDuration, SetRemainingDuration, 0, remainingDuration, Ease.Linear).OnComplete(OnTimerCompleted);
        }

        void IPropsListener.PropsWillChange()
        {

        }

        protected override Element Render()
        {
            var evictionCompensation = (uint)(Props.dailyRent * ParametersDesc.Values.RentEvictionCompensation);

            return VStack.Create(
                className: new ClassName()
                {
                    "w-100",
                    "align-items-center"
                },
                gap: 4,
                children: new Children
                {
                    SimpleContainer.Create(
                        className: new ClassName
                        {
                            "w-100",
                            "p-4"
                        },
                        context: UIContext.Modal,
                        content: VStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                P.Create(className: "text-center", text: "You are being evicted in"),
                                H6.Create(className: new ClassName()
                                {
                                    "text-red",
                                    "text-center",
                                }, text: TimeFormat.Long(GetRemainingDuration()))
                            })),

                    VStack.Create(
                        gap: 3,
                        className:"align-items-center",
                        children: new Children
                        {
                            P.Create(text: "Please collect rent and compensation"),
                            HStack.Create(
                                className: "align-items-center",
                                gap: 2,
                                children: new Children
                                {
                                    Image.Create(
                                        spriteAddress: "Items/HexCoin",
                                        height: 80,
                                        width: 80),
                                    H1.Create(text:$"{evictionCompensation}")
                                }),
                            LargeButton.Create(
                                className: "w-100",
                                label: "Collect",
                                action: OnCollectCompensation),
                            H6.Create(className: new ClassName()
                            {
                                "text-red",
                                "text-center",
                            },text: "Collecting will immediately terminate your rental")
                        })
                });
        }

        private void OnCollectCompensation()
        {
            RequestManager.Shared.RentCollectEvictionFee(Props.rentEntityId);
        }

        private float GetRemainingDuration()
        {
            return State.remainingDuration;
        }

        private void OnTimerCompleted()
        {
            //todo close window?
        }
    }

    [RishValueType]
    public struct RentalTerminalBeingEvictedViewState
    {
        public float remainingDuration;
    }

    [RishValueType]
    public struct RentalTerminalBeingEvictedViewProps
    {
        public ulong rentEntityId;
        public ulong evictionEnd;
        public uint dailyRent;
        public uint paidRent;
        public long duration;
        public long startTime;
    }
}