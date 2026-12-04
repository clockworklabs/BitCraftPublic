using BitCraft.Spacetime;
using RishUI;
using static PlayerActionController;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class Menu : RishElement<MenuProps, MenuState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.LocationState.OnUpdate += OnLocationUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += OnMobileEntityUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.LocationState.OnUpdate -= OnLocationUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= OnMobileEntityUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(LocationState.Get(Props.entityId));
                Setup(MobileEntityState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var entries = PlayerActionController.Shared.GetActions(State.tile, ActionType.ActionOrMove, true, out _, out _, out _, out _);

                return SimpleContextual.SimpleContextMenu.Create(entries: entries);
            }

            private void OnLocationUpdate(EventContext ctx, LocationState prevValue, LocationState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnMobileEntityUpdate(EventContext ctx, MobileEntityState prevValue, MobileEntityState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(LocationState state)
            {
                if (state == null) return;
                SetTile((FloatHexTile)state.SmallHexTileCoordinates);
            }

            private void Setup(MobileEntityState state)
            {
                if (state == null) return;
                SetTile(state.Location);
            }
        }

        [RishValueType]
        public struct MenuProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct MenuState
        {
            public FloatHexTile tile;
        }
    }
}