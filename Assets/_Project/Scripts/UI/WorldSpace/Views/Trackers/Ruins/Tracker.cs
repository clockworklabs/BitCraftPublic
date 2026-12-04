// using System;
// using BitCraft.Spacetime;
// using RishUI;
// using Sappy;
//
// namespace BitCraft.UI.Randy.WorldSpace
// {
//     public partial class RuinTrackers
//     {
//         public partial class Tracker : RishElement<RuinTrackerProps, RuinTrackerState>, IMountingListener, IPropsListener<RuinTrackerProps>
//         {
//             void IMountingListener.ElementDidMount()
//             {
//                 SpacetimeService.conn.Db.PortalState.OnUpdate += OnPortalUpdate;
//                 SpacetimeService.conn.Db.MobileEntityState.OnUpdate += OnMobileEntityUpdate;
//                 TrackingState.OnTracking.Add(Sappy.OnTrackingUpdate);
//             }
//
//             void IMountingListener.ElementWillUnmount()
//             {
//                 SpacetimeService.conn.Db.PortalState.OnUpdate -= OnPortalUpdate;
//                 SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= OnMobileEntityUpdate;
//                 TrackingState.OnTracking.Remove(Sappy.OnTrackingUpdate);
//             }
//
//             void IPropsListener<RuinTrackerProps>.PropsDidChange(RuinTrackerProps? prev)
//             {
//                 if (prev.HasValue && prev.Value.entityId == Props.entityId) return;
//
//                 Setup(PortalState.Get(Props.entityId));
//                 Setup(MobileEntityState.Get(Player.LocalEntityId));
//                 OnTrackingUpdate(TrackingState.EntityId);
//             }
//             void IPropsListener<RuinTrackerProps>.PropsWillChange() { }
//
//             protected override Element Render() => Props.show
//                 ? IconTracker.Create(
//                     layer: 3,
//                     trackingEntityId: Props.entityId,
//                     hexTile: Props.hexTile,
//                     icon: State.collapsed ? BasicIcons.RuinsClosed : BasicIcons.RuinsOpen,
//                     miniIcon: BasicIcons.RuinsMini,
//                     detailedMapZoom: MapZoom.Mid.To(MapZoom.VeryClose),
//                     miniMapZoom: MapZoom.MidFar | MapZoom.Minimap,
//                     menu: WorldSpace.Tracker.SimpleMenu.Create(
//                         entityId: Props.entityId,
//                         customTracking: true,
//                         actionLabel: State.tracking ? "Stop Tracking" : "Track",
//                         action: Sappy.OnCustomTrack),
//                     // infoMapZoom: MapZoom.MaxZoomIn,
//                     subtitle: State.collapsed ? "time left" : null)
//                 : Element.Null;
//
//             [SapTarget]
//             private void OnCustomTrack() => Props.onCustomTrack?.Invoke(Props.hexTile);
//
//             private void OnPortalUpdate(EventContext dbEvent, PortalState oldValue, PortalState newValue)
//             {
//                 if (newValue.EntityId != Props.entityId) return;
//
//                 Setup(newValue);
//             }
//
//             private void OnMobileEntityUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
//             {
//                 if (newValue.EntityId != Player.LocalEntityId) return;
//
//                 Setup(newValue);
//             }
//
//             private void Setup(PortalState state)
//             {
//                 SetCollapsed(!state?.Enabled ?? false);
//             }
//
//             private void Setup(MobileEntityState state)
//             {
//                 if (state == null)
//                 {
//                     SetVisible(false);
//                     return;
//                 }
//
//                 SetVisible(state.Location.ParentSmallTile.DistanceTo(Props.hexTile) <= 1600);
//             }
//
//             [SapTarget]
//             private void OnTrackingUpdate(ulong entityId) => SetTracking(entityId == Props.entityId);
//         }
//
//         [RishValueType]
//         public struct RuinTrackerProps
//         {
//             public ulong entityId;
//             public SmallHexTile hexTile;
//             public bool show;
//
//             public Action<SmallHexTile> onCustomTrack;
//         }
//
//         [RishValueType]
//         public struct RuinTrackerState
//         {
//             public bool collapsed;
//             public bool visible;
//             public bool tracking;
//         }
//     }
// }