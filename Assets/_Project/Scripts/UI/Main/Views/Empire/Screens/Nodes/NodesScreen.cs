using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class NodesScreen : RishElement<NodesScreenProps, NodesScreenState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                NodesState.Load(Props.empireEntityId);
            }
            void IPropsListener.PropsWillChange()
            {
                NodesState.Dispose();
            }

            protected override Element Render() => State.navigation switch
            {
                NodesNavigation.Disputes => Disputes.Create(backAction: Sappy.OnBackButtonClicked),
                NodesNavigation.SettlementsAndWatchtowers => SettlementsAndWatchtowers.Create(backAction: Sappy.OnBackButtonClicked),
                _ => EmpireScreen.Create(
                    tab: Tab.Nodes,
                    content: VStack.Create(
                        className: "flex-grow-1",
                        gap: 3,
                        children: new Children
                        {
                            DisputesSummary.Create(seeAllAction: Sappy.OnSeeAllDisputesClicked),
                            SettlementsAndWatchtowersSummary.Create(
                                seeAllAction: Sappy.OnSeeAllSettlementsAndWatchtowersClicked,
                                onOverlay: SappyProps.OnOverlay)
                        }))
            };

            [SapTarget]
            private void OnSeeAllDisputesClicked() => SetNavigation(NodesNavigation.Disputes);

            [SapTarget]
            private void OnSeeAllSettlementsAndWatchtowersClicked() => SetNavigation(NodesNavigation.SettlementsAndWatchtowers);

            [SapTarget]
            private void OnBackButtonClicked() => SetNavigation(NodesNavigation.Summary);
        }

        [RishValueType]
        public struct NodesScreenProps
        {
            public ulong empireEntityId;

            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct NodesScreenState
        {
            public NodesNavigation navigation;
        }
    }
}