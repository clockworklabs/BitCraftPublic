using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class MemberView : RishElement<MemberViewProps, MemberViewState>, IMountingListener, IPropsListener
        {
            private readonly List<RankInfo> _ranks = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate += EmpireRankState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate -= EmpireRankState_OnUpdate;
            }
            
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }


            protected override Element Render() => MemberViewContent.Create(
                localPlayerRank: Props.localPlayerRank,
                localPlayerHasPromotePermissions: State.localPlayerHasPromotePermissions,
                empireEntityId: State.empireEntityId,
                rank: State.rank,
                rankTitle: State.rankTitle,
                playerEntityId: Props.playerEntityId,
                ranks: State.ranks,
                playerName: State.playerName,
                playerTitle: State.playerTitle,
                saveAction: Sappy.OnContentSaved,
                overlayChangedAction: Props.overlayChangedAction
            );

            private async void InitState()
            {
                if (!Global.EmpirePlayerDataState.TryGet(Props.playerEntityId, out var empirePlayerDataState)) return;

                var vaultState = await QueryVaultState(Props.playerEntityId);
                if (vaultState == null) return;

                using (ManagedContext.New())
                {
                    _ranks.Clear();

                    foreach (var empireRankState in SpacetimeService.global.Db.EmpireRankState.EmpireEntityId.Filter(empirePlayerDataState.EmpireEntityId).OrderBy(x => x.Rank))
                    {
                        if (empireRankState.Rank == Props.localPlayerRank)
                        {
                            SetLocalPlayerHasPromotePermissions(empireRankState.HasPermission(Global.EmpirePermission.PromoteLesserRanks));
                        }

                        if (empirePlayerDataState.Rank == empireRankState.Rank)
                        {
                            SetRankTitle(empireRankState.CensoredTitle);
                        }

                        if (!empireRankState.IsAuthority) continue;

                        _ranks.Add(new RankInfo
                        {
                            rank = empireRankState.Rank,
                            title = empireRankState.CensoredTitle,
                            permissions = empireRankState.Permissions
                        });
                    }

                    SetEmpireEntityId(empirePlayerDataState.EmpireEntityId);
                    SetRank(empirePlayerDataState.Rank);
                    SetPlayerName(AuthoritiesState.GetUsername(Props.playerEntityId));
                    SetPlayerTitle(vaultState.ActiveTitle);
                    SetRanks(_ranks);
                }
            }

            private static async Task<VaultState> QueryVaultState(ulong playerEntityId) => (await SpacetimeService.conn.Db.VaultState.RemoteQuery($"WHERE entity_id = {playerEntityId}")).FirstOrDefault();

            private void EmpirePlayerDataState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (newValue.EntityId == Props.playerEntityId)
                {
                    SetRank(newValue.Rank);
                }
            }

            private void EmpireRankState_OnUpdate(Global.EventContext dbEvent, Global.EmpireRankState oldValue, Global.EmpireRankState newValue)
            {
                if (newValue.EmpireEntityId != State.empireEntityId)
                {
                    return;
                }

                if (newValue.Rank == Props.localPlayerRank)
                {
                    SetLocalPlayerHasPromotePermissions(newValue.HasPermission(Global.EmpirePermission.PromoteLesserRanks));
                }

                var index = _ranks.FindIndex(x => x.rank == newValue.Rank);
                if (index == -1)
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    _ranks[newValue.Rank] = new RankInfo
                    {
                        title = newValue.CensoredTitle,
                        permissions = newValue.Permissions
                    };

                    SetRanks(_ranks);
                }
            }

            [SapTarget]
            private void OnContentSaved(byte rank)
            {
                if (!RishUtils.SmartCompare(State.rank, rank))
                {
                    RequestManager.Shared.EmpireSetPlayerRank(State.empireEntityId, Props.playerEntityId, rank);
                }
            }
        }

        [RishValueType]
        public struct MemberViewProps
        {
            public byte? localPlayerRank;
            public ulong playerEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct MemberViewState
        {
            public bool localPlayerHasPromotePermissions;
            public ulong empireEntityId;
            public byte rank;
            public RishString rankTitle;
            public RishList<RankInfo> ranks;
            public RishString playerName;
            public RishString playerTitle;
        }

        [RishValueType]
        public struct RankInfo
        {
            public byte rank;
            public RishString title;
            public RishList<bool> permissions;
        }
    }
}