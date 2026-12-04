using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AuthorityList : RishElement<AuthorityListProps, AuthorityListState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VScrollView.Create(
                className: "empire-authorities-list",
                gap: 2,
                children: new Children
                {
                    State.listItems,
                    HStack.Create(
                        className: "empire-authority-tiles",
                        gap: 2,
                        children: State.tiles)
                });

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var listItems = new Children();
                    var tiles = new Children();

                    foreach (var empireRankState in SpacetimeService.global.Db.EmpireRankState.EmpireEntityId.Filter(Props.empireEntityId).OrderBy(x => x.Rank))
                    {
                        if (empireRankState.IsAuthority)
                        {
                            listItems.Add(AuthorityListItem.Create(
                                localPlayerRank: Props.localPlayerRank,
                                empireEntityId: empireRankState.EmpireEntityId,
                                empireRankStateEntityId: empireRankState.EntityId,
                                rank: empireRankState.Rank,
                                isSelected: empireRankState.EntityId == Props.selectedEmpireRankStateEntityId,
                                selectedPlayerEntityId: Props.selectedPlayerEntityId,
                                rankSelectedAction: OnRankSelected,
                                memberSelectedAction: OnMemberSelected,
                                addAuthorityAction: OnAddAuthority));
                            continue;
                        }

                        tiles.Add(AuthorityTile.Create(
                            empireEntityId: empireRankState.EmpireEntityId,
                            empireRankStateEntityId: empireRankState.EntityId,
                            rank: empireRankState.Rank,
                            icon: empireRankState.IsNoble ? SimplifiedIcons.Noble : SimplifiedIcons.Citizen,
                            isSelected: empireRankState.EntityId == Props.selectedEmpireRankStateEntityId,
                            rankSelectedAction: OnRankSelected
                        ));
                    }

                    SetListItems(listItems);
                    SetTiles(tiles);
                }
            }

            private void OnRankSelected(ulong empireRankStateEntityId) => Props.rankSelectedAction?.Invoke(empireRankStateEntityId);

            private void OnMemberSelected(ulong playerEntityId) => Props.memberSelectedAction?.Invoke(playerEntityId);

            private void OnAddAuthority(ulong empireRankStateEntityId) => Props.addAuthorityAction?.Invoke(empireRankStateEntityId);
        }

        [RishValueType]
        public struct AuthorityListProps
        {
            public byte? localPlayerRank;
            public ulong empireEntityId;
            public ulong selectedEmpireRankStateEntityId;
            public ulong selectedPlayerEntityId;

            [IgnoreComparison]
            public Action<ulong> rankSelectedAction;

            [IgnoreComparison]
            public Action<ulong> memberSelectedAction;

            [IgnoreComparison]
            public Action<ulong> addAuthorityAction;
        }

        [RishValueType]
        public struct AuthorityListState
        {
            public Children listItems;
            public Children tiles;
        }
    }
}