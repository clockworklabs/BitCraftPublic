using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AddAuthorityView : RishElement<AddAuthorityViewProps, AddAuthorityViewState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireRankState.OnUpdate += EmpireRankState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireRankState.OnUpdate -= EmpireRankState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => AddAuthorityViewContent.Create(
                empireEntityId: State.empireEntityId,
                rankTitle: State.rankTitle,
                permissions: State.permissions,
                saveAction: OnContentSaved
            );

            private void InitState()
            {
                if (!Global.EmpireRankState.TryGet(Props.empireRankStateEntityId, out var empireRankState))
                {
                    return;
                }

                SetEmpireEntityId(empireRankState.EmpireEntityId);
                SetRank(empireRankState.Rank);
                SetRankTitle(empireRankState.CensoredTitle);
                using (ManagedContext.New())
                {
                    SetPermissions(empireRankState.Permissions);
                }
            }

            private void EmpireRankState_OnUpdate(Global.EventContext dbEvent, Global.EmpireRankState oldValue, Global.EmpireRankState newValue)
            {
                if (newValue.EntityId != Props.empireRankStateEntityId)
                {
                    return;
                }

                SetRankTitle(newValue.CensoredTitle);
                using (ManagedContext.New())
                {
                    SetPermissions(newValue.Permissions);
                }
            }

            private void OnContentSaved(ulong playerEntityId)
            {
                RequestManager.Shared.EmpireSetPlayerRank(State.empireEntityId, playerEntityId, State.rank);
            }
        }

        [RishValueType]
        public struct AddAuthorityViewProps
        {
            public ulong empireRankStateEntityId;
        }

        [RishValueType]
        public struct AddAuthorityViewState
        {
            public ulong empireEntityId;
            public byte rank;
            public RishString rankTitle;
            public RishList<bool> permissions;
        }
    }
}