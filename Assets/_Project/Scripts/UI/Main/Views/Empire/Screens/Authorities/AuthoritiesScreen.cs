using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AuthoritiesScreen : RishElement<AuthoritiesScreenProps, AuthoritiesScreenState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                AuthoritiesState.Dispose();
            }

            void IPropsListener.PropsDidChange()
            {
                if (AuthoritiesState.EmpireEntityId != Props.empireEntityId)
                {
                    AuthoritiesState.Dispose();
                    AuthoritiesState.Load(Props.empireEntityId);
                }

                InitState();
            }
            void IPropsListener.PropsWillChange() { }


            protected override Element Render() => EmpireScreen.Create(
                tab: Tab.Authorities,
                content: HStack.Create(
                    className: "flex-grow-1",
                    gap: 4,
                    children: new Children
                    {
                        AuthorityList.Create(
                            localPlayerRank: Props.localPlayerRank,
                            empireEntityId: Props.empireEntityId,
                            selectedEmpireRankStateEntityId: State.selectedEmpireRankStateEntityId,
                            selectedPlayerEntityId: State.selectedPlayerEntityId,
                            rankSelectedAction: Sappy.OnRankSelected,
                            memberSelectedAction: Sappy.OnMemberSelected,
                            addAuthorityAction: Sappy.OnAddAuthorityClicked
                        ),
                        AuthorityDetails.Create(
                            localPlayerRank: Props.localPlayerRank,
                            selectedEmpireRankStateEntityId: State.selectedEmpireRankStateEntityId,
                            selectedPlayerEntityId: State.selectedPlayerEntityId,
                            addAuthorityEmpireRankStateEntityId: State.addAuthorityEmpireRankStateEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                    }));

            private void InitState()
            {
                var empirePlayerDataState = SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(Props.empireEntityId).FirstOrDefault(x => x.IsEmperor);
                if (empirePlayerDataState != null)
                {
                    SetSelectedPlayerEntityId(empirePlayerDataState.EntityId);
                }
            }

            [SapTarget]
            private void OnRankSelected(ulong empireRankStateEntityId)
            {
                SetSelectedEmpireRankStateEntityId(empireRankStateEntityId);
                SetSelectedPlayerEntityId(0);
                SetAddAuthorityEmpireRankStateEntityId(0);
            }

            [SapTarget]
            private void OnMemberSelected(ulong playerEntityId)
            {
                SetSelectedEmpireRankStateEntityId(0);
                SetSelectedPlayerEntityId(playerEntityId);
                SetAddAuthorityEmpireRankStateEntityId(0);
            }

            [SapTarget]
            private void OnAddAuthorityClicked(ulong empireRankStateEntityId)
            {
                SetSelectedEmpireRankStateEntityId(0);
                SetSelectedPlayerEntityId(0);
                SetAddAuthorityEmpireRankStateEntityId(empireRankStateEntityId);
            }
        }

        [RishValueType]
        public struct AuthoritiesScreenProps
        {
            public ulong empireEntityId;
            public byte? localPlayerRank;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct AuthoritiesScreenState
        {
            public ulong selectedEmpireRankStateEntityId;
            public ulong selectedPlayerEntityId;
            public ulong addAuthorityEmpireRankStateEntityId;
        }
    }
}