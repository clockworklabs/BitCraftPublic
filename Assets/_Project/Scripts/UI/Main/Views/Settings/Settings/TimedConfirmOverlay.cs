using System;
using Motion;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class TimedConfirmOverlay : RishElement<TimedConfirmOverlayProps, TimedConfirmOverlayState>, IPropsListener
        {
            private TweenAnimationId<float> _timerId;

            void IPropsListener.PropsDidChange()
            {
                _timerId.Stop();

                SetTimeRemaining(10f);
                _timerId = DoMotion.Tween(GetTimeRemaining, SetTimeRemaining, 0, State.timeRemaining, Ease.Linear).OnComplete(OnTimerCompleted);
            }

            void IPropsListener.PropsWillChange()
            {
                _timerId.Stop();
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "settings-overlay",
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(
                        className: "text-center",
                        text: Props.title),
                    P.Create(
                        className: "text-center",
                        text: $"You have adjusted your {{0}} settings, please confirm these changes if you would like to keep them.|~{Props.screenName.ToLower()}"),
                    H6.Create(
                        className: "text-center",
                        text: $"Changes will revert in {{0}}|~{TimeFormat.Short(State.timeRemaining, false)}"),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Confirm",
                                action: OnConfirmButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked)
                        })
                });

            private float GetTimeRemaining() => State.timeRemaining;

            private void OnTimerCompleted() => Props.expiredAction?.Invoke();

            private void OnConfirmButtonClicked() => Props.confirmAction?.Invoke();

            private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
        }

        [RishValueType]
        public struct TimedConfirmOverlayProps
        {
            public RishString title;
            public RishString screenName;

            [IgnoreComparison]
            public Action confirmAction;

            [IgnoreComparison]
            public Action cancelAction;

            [IgnoreComparison]
            public Action expiredAction;
        }

        [RishValueType]
        public struct TimedConfirmOverlayState
        {
            public float timeRemaining;
        }
    }
}