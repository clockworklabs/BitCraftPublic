using System;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class LeaveEmpireOverlay : RishElement<LeaveEmpireOverlayProps, LeaveEmpireOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-modal-overlays",
                    "text-center",
                    "themed",
                    "text-azure"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Leave Empire"),
                    P.Create(text: $"Are you sure you want to leave {{0}}?|~{I18N.DontLocalize(State.empireName)}"),
                    P.Create(text: $"<b>You can join {{0}} again via any claim aligned to the empire or any of its watchtowers.</b>|~{I18N.DontLocalize(State.empireName)}", enableRichText: true),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Leave",
                                irreversible: true,
                                action: Sappy.OnLeaveButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: SappyProps.CloseAction)
                        })
                });

            private void InitState()
            {
                if (Global.EmpireState.TryGet(Props.empireEntityId, out var empireState))
                {
                    SetEmpireName(empireState.CensoredName);
                }
            }

            [SapTarget]
            private void OnLeaveButtonClicked()
            {
                RequestManager.Shared.EmpirePlayerLeave(Props.empireEntityId);

                CloseAction();
            }
        }

        [RishValueType]
        public struct LeaveEmpireOverlayProps
        {
            public ulong empireEntityId;

            [IgnoreComparison]
            public Action closeAction;
        }

        [RishValueType]
        public struct LeaveEmpireOverlayState
        {
            public RishString empireName;
        }
    }
}