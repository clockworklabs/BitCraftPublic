using System;
using System.Linq;
using BitCraft.Internationalization;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        private partial class WithdrawEmpireOverlay : RishElement<WithdrawEmpireOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-overlay",
                    "text-center"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Withdraw from Empire"),
                    P.Create(text: $"Are you sure you want to withdraw from {{0}} empire.|~{I18N.DontLocalize(Props.empireName)}"),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Withdraw",
                                action: Sappy.OnWithdraw),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: SappyProps.CloseAction)
                        })
                });

            [SapTarget]
            private void OnWithdraw()
            {
                RequestManager.Shared.EmpireLeave(Props.buildingEntityId);

                CloseAction();
            }
        }

        [RishValueType]
        public struct WithdrawEmpireOverlayProps
        {
            public ulong buildingEntityId;
            public RishString empireName;

            [IgnoreComparison]
            public Action closeAction;
        }
    }
}