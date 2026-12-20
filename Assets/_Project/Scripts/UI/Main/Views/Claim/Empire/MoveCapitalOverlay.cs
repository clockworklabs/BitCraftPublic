using System;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        public partial class MoveCapitalOverlay : RishElement<MoveCapitalOverlayProps, MoveCapitalOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetClaimName(ClaimState.Get(Props.claimEntityId)?.Name);
                SetEmpireCurrency(Global.EmpireState.Get(Props.empireEntityId)?.EmpireCurrencyTreasury ?? 0);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-overlay",
                    "text-center"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Move capital"),
                    P.Create(text: $"Are you sure you want to make {{0}} the new capital of {{1}}?|~{I18N.DontLocalize(State.claimName)}|~{I18N.DontLocalize(Props.empireName)}"),
                    P.Create(
                        className: "text-red",
                        text: "All foundries including their Hexite Capsules will be destroyed."),
                    EmpireCurrencyRequirement.Create(count: (int)State.empireCurrency, required: (int)ParametersDesc.Values.EmpireMoveCapitalCurrencyCost),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                label: "Move capital",
                                action: Sappy.MoveCapital,
                                disabled: State.empireCurrency < ParametersDesc.Values.EmpireMoveCapitalCurrencyCost,
                                irreversible: true),
                            SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: SappyProps.CloseAction)
                        })
                });

            [SapTarget]
            private void MoveCapital()
            {
                RequestManager.Shared.EmpireMoveCapital(Props.claimEntityId);
                CloseAction();
            }
        }

        [RishValueType]
        public struct MoveCapitalOverlayProps
        {
            public ulong claimEntityId;
            public ulong empireEntityId;
            public RishString empireName;

            [IgnoreComparison]
            public Action closeAction;
        }

        [RishValueType]
        public struct MoveCapitalOverlayState
        {
            public RishString claimName;
            public uint empireCurrency;
        }
    }
}