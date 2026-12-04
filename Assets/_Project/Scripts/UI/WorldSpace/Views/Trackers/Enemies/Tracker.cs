using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class EnemyTrackers
    {
        public partial class Tracker : RishElement<EnemyTrackerProps, EnemyTrackerState>, IMountingListener, IPropsListener<EnemyTrackerProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.conn.Db.EnemyState.OnUpdate += Sappy.EnemyState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.conn.Db.EnemyState.OnUpdate -= Sappy.EnemyState_OnUpdate;
            }

            void IPropsListener<EnemyTrackerProps>.PropsDidChange(EnemyTrackerProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(MobileEntityState.Get(Props.entityId));
                Setup(EnemyState.Get(Props.entityId));
            }
            void IPropsListener<EnemyTrackerProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (!Props.show || !EnemyDesc.TryGet(State.type, out var description))
                {
                    return Element.Null;
                }

                var isHostile = description.Behavior is EnemyDesc.BehaviorType.Aggressive;

                return IconTracker.Create(
                    layer: 0,
                    hexTile: State.hexTile,
                    icon: isHostile ? BasicIcons.HostileCreature : BasicIcons.NeutralCreature,
                    miniIcon: BasicIcons.Triangle,
                    normalColor: isHostile ? "red" : "yellow",
                    hoveredColor: isHostile ? "pink" : "mustard",
                    pressedColor: isHostile ? "maroon" : "mud",
                    detailedMapZoom: MapZoom.VeryClose,
                    miniMapZoom: MapZoom.MidClose.To(MapZoom.Close) | MapZoom.Minimap,
                    // infoMapZoom: MapZoom.MaxZoomIn,
                    title: description.Name);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, MobileEntityState>.UpdateEventHandler))]
            private void MobileEntityState_OnUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, EnemyState>.UpdateEventHandler))]
            private void EnemyState_OnUpdate(EventContext dbEvent, EnemyState oldValue, EnemyState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(MobileEntityState state) => SetHexTile(state?.Location.ParentSmallTile ?? default);
            private void Setup(EnemyState state) => SetType(state?.EnemyType ?? EnemyType.None);
        }

        [RishValueType]
        public struct EnemyTrackerProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct EnemyTrackerState
        {
            public SmallHexTile hexTile;
            public EnemyType type;
        }
    }
}