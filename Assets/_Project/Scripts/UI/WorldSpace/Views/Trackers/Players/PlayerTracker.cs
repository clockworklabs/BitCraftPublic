using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlayerTrackers
    {
        public partial class PlayerTracker : RishElement<PlayerTrackerProps, PlayerTrackerState>, IMountingListener, IPropsListener<PlayerTrackerProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += Sappy.EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += Sappy.EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += Sappy.EmpirePlayerDataState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= Sappy.EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= Sappy.EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= Sappy.EmpirePlayerDataState_OnDelete;
            }

            void IPropsListener<PlayerTrackerProps>.PropsDidChange(PlayerTrackerProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(MobileEntityState.Get(Props.entityId));
                Setup(Global.EmpirePlayerDataState.Get(Props.entityId));
            }
            void IPropsListener<PlayerTrackerProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (!Props.show) return Element.Null;

                var isSameEmpire = Props.localPlayerEmpireEntityId > 0 && Props.localPlayerEmpireEntityId == State.empireEntityId;

                return IconTracker.Create(
                    layer: 10,
                    hexTile: State.hexTile,
                    icon: isSameEmpire ? BasicIcons.PlayerClaim : BasicIcons.Player,
                    miniIcon: BasicIcons.Diamond,
                    normalColor: isSameEmpire ? "green" : "sea",
                    hoveredColor: isSameEmpire ? "lime" : "cloud",
                    pressedColor: isSameEmpire ? "mint" : "azure",
                    detailedMapZoom: MapZoom.VeryClose,
                    miniMapZoom: MapZoom.MidClose.To(MapZoom.Close) | MapZoom.Minimap);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, MobileEntityState>.UpdateEventHandler))]
            private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState oldRow, MobileEntityState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
            private void EmpirePlayerDataState_OnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(row);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.UpdateEventHandler))]
            private void EmpirePlayerDataState_OnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldRow, Global.EmpirePlayerDataState newRow)
            {
                if (newRow.EntityId != Props.entityId || oldRow.EmpireEntityId == newRow.EmpireEntityId)
                {
                    return;
                }

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
            private void EmpirePlayerDataState_OnDelete(Global.EventContext context, Global.EmpirePlayerDataState row)
            {
                if (row.EntityId != Props.entityId)
                {
                    return;
                }

                Setup((Global.EmpirePlayerDataState)null);
            }

            private void Setup(MobileEntityState state) => SetHexTile(state?.Location.ParentSmallTile ?? default);
            private void Setup(Global.EmpirePlayerDataState state) => SetEmpireEntityId(state?.EmpireEntityId ?? 0);
        }

        [RishValueType]
        public struct PlayerTrackerProps
        {
            public ulong entityId;
            public bool show;
            public ulong localPlayerEmpireEntityId;
        }

        [RishValueType]
        public struct PlayerTrackerState
        {
            public SmallHexTile hexTile;
            public ulong empireEntityId;
        }
    }
}