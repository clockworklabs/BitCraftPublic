using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class ClaimTracker : RishElement<ClaimTrackerProps, ClaimTrackerState>, IMountingListener, IPropsListener<ClaimTrackerProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += Sappy.PlayerUsernameState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= Sappy.PlayerUsernameState_OnUpdate;
            }

            void IPropsListener<ClaimTrackerProps>.PropsDidChange(ClaimTrackerProps? prev)
            {
                if (prev.HasValue && prev.Value.ownerEntityId == Props.ownerEntityId) return;

                Setup();
            }
            void IPropsListener<ClaimTrackerProps>.PropsWillChange() { }

            protected override Element Render()
            {
                Tier? tier = Props.isNeutral ? null : Props.tier;
                return Props.show
                    ? CommonTracker.Create(
                        entityId: Props.entityId,
                        isNeutral: Props.isNeutral,
                        buildingEntityId: Props.buildingEntityId,
                        layer: 1,
                        hexTile: Props.hexTile,
                        name: I18N.DontLocalize(Props.name),
                        subtitle: !string.IsNullOrEmpty(State.ownerUsername) ? $"{{0}}'s claim|~{I18N.DontLocalize(State.ownerUsername)}".ToUpper() : string.Empty,
                        tier: tier,
                        isLocalPlayerHome: Props.isLocalPlayerHome,
                        isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                        waystoneEntityId: Props.waystoneEntityId,
                        waystoneHexTile: Props.waystoneHexTile,
                        discovered: Props.discovered,
                        detailed: Tracker.Centered(
                            zoom: (Props.isNeutral || Props.tier >= 3 ? MapZoom.VeryFar : MapZoom.Mid).To(MapZoom.VeryClose),
                            normal: ClaimTrackerContent.Create(
                                state: MapTrackerState.Normal,
                                supplied: Props.supplied,
                                tier: tier,
                                isLocalPlayerHome: Props.isLocalPlayerHome,
                                isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                                hasWaystone: Props.hasWaystone,
                                discovered: Props.discovered),
                            hovered: ClaimTrackerContent.Create(
                                state: MapTrackerState.Hovered,
                                supplied: Props.supplied,
                                tier: tier,
                                isLocalPlayerHome: Props.isLocalPlayerHome,
                                isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                                hasWaystone: Props.hasWaystone,
                                discovered: Props.discovered),
                            pressed: ClaimTrackerContent.Create(
                                state: MapTrackerState.Pressed,
                                supplied: Props.supplied,
                                tier: tier,
                                isLocalPlayerHome: Props.isLocalPlayerHome,
                                isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                                hasWaystone: Props.hasWaystone,
                                discovered: Props.discovered)),
                        mini: Tracker.Centered(
                            zoom: MapZoom.Minimap,
                            normal: ClaimTrackerContent.Create(
                                state: MapTrackerState.Normal,
                                mini: true),
                            hovered: ClaimTrackerContent.Create(
                                state: MapTrackerState.Hovered,
                                mini: true),
                            pressed: ClaimTrackerContent.Create(
                                state: MapTrackerState.Pressed,
                                mini: true)))
                : Element.Null;
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerUsernameState>.UpdateEventHandler))]
            private void PlayerUsernameState_OnUpdate(EventContext dbEvent, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != Props.ownerEntityId) return;

                Setup(newValue.CensoredUsername);
            }

            private async void Setup()
            {
                if (Props.ownerEntityId == 0) return;

                string censoredName = null;
                if (PlayerUsernameState.TryGet(Props.ownerEntityId, out var playerUsernameState))
                {
                    censoredName = playerUsernameState.CensoredUsername;
                }
                else
                {
                    var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.ownerEntityId}");
                    censoredName = results.FirstOrDefault()?.CensoredUsername;
                }
                Setup(censoredName);
            }

            private void Setup(string censoredUsername) => SetOwnerUsername(censoredUsername);
        }

        [RishValueType]
        public struct ClaimTrackerProps
        {
            public ulong entityId;
            public ulong buildingEntityId;
            public bool show;
            public SmallHexTile hexTile;
            public RishString name;
            public ulong ownerEntityId;
            public bool supplied;
            public Tier tier;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
            public ulong waystoneEntityId;
            public SmallHexTile waystoneHexTile;
            public bool discovered;

            public bool isNeutral => ownerEntityId <= 0;

            public bool hasWaystone => waystoneEntityId > 0;
        }

        [RishValueType]
        public struct ClaimTrackerState
        {
            public RishString ownerUsername;
        }
    }
}