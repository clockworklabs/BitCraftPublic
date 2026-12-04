using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class RankView : RishElement<RankViewProps, RankViewState>, IMountingListener, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireRankState.OnUpdate += EmpireRankState_OnUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate += EmpireState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireRankState.OnUpdate -= EmpireRankState_OnUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate -= EmpireState_OnUpdate;
            }

            protected override Element Render() => RankViewContent.Create(
                localPlayerRank: Props.localPlayerRank,
                rank: State.rank,
                title: State.title,
                permissions: State.permissions,
                nobilityThreshold: State.nobilityThreshold,
                saveAction: OnContentSaved
            );

            private void InitState()
            {
                if (!Global.EmpireRankState.TryGet(Props.empireRankStateEntityId, out var empireRankState) ||
                    !Global.EmpireState.TryGet(empireRankState.EmpireEntityId, out var empireState))
                {
                    return;
                }

                SetEmpireEntityId(empireRankState.EmpireEntityId);
                SetRank(empireRankState.Rank);
                SetTitle(empireRankState.CensoredTitle);
                using (ManagedContext.New())
                {
                    SetPermissions(empireRankState.Permissions);
                }
                SetNobilityThreshold(empireState.NobilityThreshold);
            }

            private void EmpireRankState_OnUpdate(Global.EventContext dbEvent, Global.EmpireRankState oldValue, Global.EmpireRankState newValue)
            {
                if (newValue.EntityId != Props.empireRankStateEntityId)
                {
                    return;
                }

                SetTitle(newValue.CensoredTitle);
                using (ManagedContext.New())
                {
                    SetPermissions(newValue.Permissions);
                }
            }

            private void EmpireState_OnUpdate(Global.EventContext dbEvent, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId == State.empireEntityId)
                {
                    SetNobilityThreshold(newValue.NobilityThreshold);
                }
            }

            private void OnContentSaved(RishString title, RishList<bool> permissions, int nobilityThreshold)
            {
                if (!RishUtils.SmartCompare(State.title, title))
                {
                    RequestManager.Shared.EmpireSetRankTitle(State.empireEntityId, State.rank, title);
                }

                if (!RishUtils.SmartCompare(State.permissions, permissions))
                {
                    RequestManager.Shared.EmpireUpdatePermissions(State.empireEntityId, State.rank, permissions.ToList());
                }

                if (!RishUtils.SmartCompare(State.nobilityThreshold, nobilityThreshold))
                {
                    RequestManager.Shared.EmpireSetNobilityThreshold(nobilityThreshold);
                }
            }
        }

        [RishValueType]
        public struct RankViewProps
        {
            public byte? localPlayerRank;
            public ulong empireRankStateEntityId;
        }

        [RishValueType]
        public struct RankViewState
        {
            public ulong empireEntityId;
            public byte rank;
            public RishString title;
            public RishList<bool> permissions;
            public int nobilityThreshold;
        }
    }
}