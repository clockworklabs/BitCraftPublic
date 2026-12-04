using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class SummaryScreen : RishElement<SummaryScreenProps, SummaryScreenState>
        {
            protected override Element Render() => State.navigation switch
            {
                SummaryNavigation.Summary => EmpireScreen.Create(
                    tab: Tab.Summary,
                    content: VStack.Create(
                        className: "flex-grow-1",
                        gap: 3,
                        children: new Children
                        {
                            /*
                            Shards.Create(
                                empireEntityId: Props.empireEntityId,
                                localPlayerRank: Props.localPlayerRank,
                                overlayChangedAction: Props.overlayChangedAction),
                            */
                            EmpireCurrency.Create(
                                empireEntityId: Props.empireEntityId,
                                localPlayerRank: Props.localPlayerRank,
                                overlayChangedAction: Props.overlayChangedAction),
                            Stats.Create(new StatsProps { empireEntityId = Props.empireEntityId }),
                            DirectiveMessage.Create(
                                empireEntityId: Props.empireEntityId,
                                localPlayerRank: Props.localPlayerRank),
                            Props.localPlayerRank.HasValue
                                ? Global.EmpireRankState.IsEmperorRank(Props.localPlayerRank.Value)
                                    ? SmallButton.Create(
                                        label: "Empire Options",
                                        type: SmallButton.Type.Secondary,
                                        action: Sappy.OnEmpireOptionsButtonClicked)
                                    : SmallButton.Create(
                                        label: "Leave Empire",
                                        type: SmallButton.Type.Secondary,
                                        action: Sappy.OnLeaveEmpireButtonClicked)
                                : Element.Null
                        })),
                SummaryNavigation.EmpireOptions => EmpireOptions.Create(
                    empireEntityId: Props.empireEntityId,
                    backAction: Sappy.OnBackButtonClicked,
                    overlayChangedAction: Props.overlayChangedAction)
            };

            [SapTarget]
            private void OnEmpireOptionsButtonClicked() => SetNavigation(SummaryNavigation.EmpireOptions);

            [SapTarget]
            private void OnBackButtonClicked() => SetNavigation(SummaryNavigation.Summary);

            [SapTarget]
            private void OnLeaveEmpireButtonClicked()
            {
                using (ManagedContext.New())
                {
                    OverlayChangedAction(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = LeaveEmpireOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            closeAction: Sappy.CloseOverlay)
                    });
                }
            }

            [SapTarget]
            private void CloseOverlay() => OverlayChangedAction(Element.Null);
        }

        [RishValueType]
        public struct SummaryScreenProps
        {
            public ulong empireEntityId;
            public byte? localPlayerRank;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct SummaryScreenState
        {
            public SummaryNavigation navigation;
        }
    }
}