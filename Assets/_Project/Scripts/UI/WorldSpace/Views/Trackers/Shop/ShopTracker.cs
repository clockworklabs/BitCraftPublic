using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    // TODO: We can improve performance by following a pattern similar to DungeonTrackers
    public partial class ShopTracker : RishElement<ShopTrackerProps, ShopTrackerState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            TrackingState.OnTracking.Add(Sappy.OnTracking);
            OnTracking(TrackingState.EntityId);
        }

        void IMountingListener.ElementWillUnmount()
        {
            TrackingState.OnTracking.Remove(Sappy.OnTracking);
        }

        protected override Element Render() => Props.show && State.entityId > 0
            ? IconTracker.Create(
                layer: 3,
                trackingEntityId: State.entityId,
                hexTile: State.hexTile,
                icon: BasicIcons.Stall,
                detailedMapZoom: MapZoom.Map | MapZoom.Minimap,
                title: State.name)
            : Element.Null;

        [SapTarget]
        private async void OnTracking(ulong entityId)
        {
            if (entityId > 0)
            {
                BuildingState buildingState;
                DeployableStateV2 deployableState;
                if (!BuildingState.TryGet(entityId, out buildingState))
                {
                    if (!DeployableStateV2.TryGet(entityId, out deployableState))
                    {
                        var buildingResults = await SpacetimeService.conn.Db.BuildingState.RemoteQuery($"WHERE entity_id = {entityId}");
                        if (buildingResults.Length > 0)
                        {
                            buildingState = buildingResults[0];
                        }
                        else
                        {
                            var deployableResults = await SpacetimeService.conn.Db.DeployableStateV2.RemoteQuery($"WHERE entity_id = {entityId}");
                            if (deployableResults.Length > 0)
                            {
                                deployableState = deployableResults[0];
                            }
                        }
                    }
                }
                else
                {
                    deployableState = null;
                }

                string name = null;
                SmallHexTile? hexTile = null;
                if (buildingState != null)
                {
                    if (BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var desc) && desc.HasCategory(BuildingCategory.Barter))
                    {
                        if (!LocationState.TryGet(entityId, out var locationState))
                        {
                            var locationResults = await SpacetimeService.conn.Db.LocationState.RemoteQuery($"WHERE entity_id = {entityId}");
                            if (locationResults.Length > 0)
                            {
                                locationState = locationResults[0];
                            }
                        }

                        if (locationState != null)
                        {
                            var nickname = BuildingNicknameState.Get(buildingState.EntityId);
                            name = string.IsNullOrWhiteSpace(nickname?.CensoredNickname) ? desc.Name : I18N.DontLocalize(nickname.CensoredNickname);
                            hexTile = locationState.SmallHexTileCoordinates;
                        }
                    }
                }
                else if (deployableState != null)
                {
                    if (DeployableDesc.TryGet(deployableState.DeployableDescriptionId, out var desc) && desc.Barter > 0)
                    {
                        if (!MobileEntityState.TryGet(entityId, out var mobileEntityState))
                        {
                            var mobileEntityResults = await SpacetimeService.conn.Db.MobileEntityState.RemoteQuery($"WHERE entity_id = {entityId}");
                            if (mobileEntityResults.Length > 0)
                            {
                                mobileEntityState = mobileEntityResults[0];
                            }
                        }

                        if (mobileEntityState != null)
                        {
                            name = string.IsNullOrWhiteSpace(deployableState.CensoredNickname) ? desc.Name : I18N.DontLocalize(deployableState.CensoredNickname);
                            hexTile = mobileEntityState.Location.ParentSmallTile;
                        }
                    }
                }

                if (hexTile.HasValue)
                {
                    SetEntityId(entityId);
                    SetName(name);
                    SetHexTile(hexTile.Value);
                    return;
                }
            }

            SetEntityId(0);
        }
    }

    [RishValueType]
    public struct ShopTrackerProps
    {
        public bool show;
    }

    [RishValueType]
    public struct ShopTrackerState
    {
        public ulong entityId;
        public RishString name;
        public SmallHexTile hexTile;
    }
}