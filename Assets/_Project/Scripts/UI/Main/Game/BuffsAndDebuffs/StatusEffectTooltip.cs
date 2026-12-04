using Motion;
using RishUI;
using Roots;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class StatusEffectTooltip : RishElement<StatusEffectTooltipProps, StatusEffectTooltipState>, IMountingListener, IPropsListener
    {
        private TweenAnimationId<float> _timerId;

        void IMountingListener.ElementDidMount() { }
        void IMountingListener.ElementWillUnmount() => _timerId.Stop();

        void IPropsListener.PropsDidChange()
        {
            _timerId.Stop();

            if (Props.duration <= 0)
            {
                return;
            }

            var elapsed = ServerTime.CurrentTime / 1000 - Props.startTime;
            var remainingDuration = Mathf.Max(Props.duration - elapsed, 0);
            SetRemainingDuration(remainingDuration);

            _timerId = DoMotion.Tween(GetRemainingDuration, SetRemainingDuration, 0, remainingDuration, Ease.Linear);
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => Div.Create(
            className: "player-status-tooltip",
            children: new Children
            {
                VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        H5.Create(text: Props.headerText),
                        VStack.Create(gap: 0, children: new Children
                        {
                            P.Create(text: Props.descriptionText),
                            State.remainingDuration > 0f
                                ? P.Create(className: new ClassName
                                    {
                                        "themed",
                                        "text-azure--6"
                                    },
                                    text: TimeFormat.Long(State.remainingDuration))
                                : Element.Null
                        })
                    }),
            });

        private float GetRemainingDuration() => State.remainingDuration;
    }

    [RishValueType]
    public struct StatusEffectTooltipProps
    {
        public RishString headerText;
        public RishString descriptionText;
        public int startTime;
        public int duration;
    }

    [RishValueType]
    public struct StatusEffectTooltipState
    {
        public float remainingDuration;
    }
}