using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TeleportTracker : RishElement<TeleportTrackerProps, TeleportTrackerState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.PlayerState.OnUpdate += Sappy.PlayerState_OnUpdate;
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += Sappy.ActiveBuffState_OnUpdate;
            if (OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Teleport))
            {
                SetLearnt(true);
            }
            else
            {
                OnboardingFeatures.OnFeatureEnabled += Sappy.OnboardingFeatures_OnEnabled;
            }

            Setup(PlayerState.Get(Player.LocalEntityId));
            Setup(ActiveBuffState.Get(Player.LocalEntityId));
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.PlayerState.OnUpdate -= Sappy.PlayerState_OnUpdate;
            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate -= Sappy.ActiveBuffState_OnUpdate;
            if (!State.learnt)
            {
                OnboardingFeatures.OnFeatureEnabled -= Sappy.OnboardingFeatures_OnEnabled;
            }
        }

        protected override Element Render()
        {
            if (!Props.show || State.inClaim || !State.learnt) return Element.Null;

            return CircularTracker.Create(
                layer: uint.MaxValue,
                hexTile: State.hexTile,
                icon: BasicIcons.Teleport,
                normalColor: "yellow",
                hoveredColor: "mustard",
                pressedColor: "mud",
                detailedMapZoom: MapZoom.Mid.To(MapZoom.VeryClose) | MapZoom.Minimap,
                // miniMapZoom: MapZoom.MidFar | MapZoom.Minimap,
                // infoMapZoom: MapZoom.MaxZoomIn,
                disabled: !State.ready,
                title: "Home",
                subtitle: State.ready ? "Teleport ready" : "Teleport not ready",
                menu: Tracker.SimpleMenu.Create(
                    title: "Quick Teleport",
                    actionLabel: "Teleport",
                    hexTile: State.hexTile,
                    action: Sappy.DoAction));
        }

        [SapTarget]
        private void DoAction() => RequestManager.Shared.StartPlayerQuickTeleport();

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerState>.UpdateEventHandler))]
        private void PlayerState_OnUpdate(EventContext context, PlayerState oldRow, PlayerState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId) return;

            Setup(newRow);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ActiveBuffState>.UpdateEventHandler))]
        private void ActiveBuffState_OnUpdate(EventContext context, ActiveBuffState oldRow, ActiveBuffState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId) return;

            Setup(newRow);
        }

        [SapTarget]
        private void OnboardingFeatures_OnEnabled(OnboardingFeatures.Feature value)
        {
            if (value != OnboardingFeatures.Feature.Teleport) return;

            SetLearnt(true);

            OnboardingFeatures.OnFeatureEnabled -= Sappy.OnboardingFeatures_OnEnabled;
        }

        private async void Setup(PlayerState state)
        {
            if (state == null)
            {
                SetInClaim(true);
                return;
            }


            var teleportLocation = state.TeleportLocation;
            SetHexTile(teleportLocation.Location.Coordinates);
            var locationType = teleportLocation.LocationType;
            SetInClaim(locationType != TeleportLocationType.BirthLocation && locationType != TeleportLocationType.CustomLocation);
        }
        private void Setup(ActiveBuffState state) =>
            SetReady(state != null);
    }

    [RishValueType]
    public struct TeleportTrackerProps
    {
        public bool show;
    }

    [RishValueType]
    public struct TeleportTrackerState
    {
        public bool learnt;
        public SmallHexTile hexTile;
        public bool inClaim;
        public bool ready;
    }
}