using System;
using System.Drawing;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AlertModal : RishElement<AlertModalProps, AlertModalState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            Setup();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            // NOTE: endTime is in microseconds and Duration is in minutes
            var startTimeMs = (State.endTime / 1000 - (long)(State.duration * 60 * 1000));

            return Modal.Create(
                className: "alert-modal",
                guid: (ulong)ModalType.Alert,
                size: Modal.Size.SM,
                open: true,
                title: State.title,
                icon: BasicIcons.Exclaim,
                content: VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        VStack.Create(
                            className: "py-3",
                            gap: 3,
                            children: new Children
                            {
                                P.Create(text: State.message),
                                State.showTimer
                                    ? RTL.Create(size: RTL.Size.S600, details: 4)
                                    : Element.Null,
                                State.showTimer
                                    ? TimerBar.Create(
                                        startTimeMs: startTimeMs,
                                        duration: State.duration * 60)
                                    : Element.Null
                            }),
                        VStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                LargeButton.Create(action: State.useDismissForever ? DismissForever : Dismiss, label: "Dismiss")
                            })
                    }),
                closeAction: Dismiss);
        }

        private void Dismiss() => Props.dismissAction?.Invoke(Props.entityId);
        private void DismissForever() => Props.dismissForeverAction?.Invoke(Props.entityId);

        private void Setup()
        {
            if (!AlertState.TryGet(Props.entityId, out var alert))
            {
                ResetState();
                return;
            }
            var alertDesc = AlertDesc.Get(alert.AlertType);

            SetDuration(alertDesc.Duration);
            SetEndTime(alert.EndTimestamp.MicrosecondsSinceUnixEpoch);
            SetUseDismissForever(true);
            SetShowTimer(alertDesc.ShowTimer);
            SetMessage(alertDesc.Body);
            SetTitle(alertDesc.Header);
        }
    }

    [RishValueType]
    public struct AlertModalProps
    {
        public ulong entityId;

        [IgnoreComparison]
        public Action<ulong> dismissAction;
        [IgnoreComparison]
        public Action<ulong> dismissForeverAction;
    }

    [RishValueType]
    public struct AlertModalState
    {
        public long endTime;
        public RishString title;
        public float duration;
        public bool showTimer;
        public bool useDismissForever;
        public RishString message;
    }
}