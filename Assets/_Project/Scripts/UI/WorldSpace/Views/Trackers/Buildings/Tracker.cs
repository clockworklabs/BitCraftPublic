using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class BuildingTrackers
    {
        public partial class BuildingTracker : RishElement<BuildingTrackerProps, BuildingTrackerState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.LocationState.OnUpdate += Sappy.LocationState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.LocationState.OnUpdate -= Sappy.LocationState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(BuildingState.Get(Props.entityId));
                Setup(LocationState.Get(Props.entityId));
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Props.show
                ? IconTracker.Create(
                    layer: 3,
                    trackingEntityId: Props.entityId,
                    hexTile: State.hexTile,
                    icon: State.iconAddress,
                    miniIcon: State.iconAddress,
                    detailedMapZoom: MapZoom.Map,
                    miniMapZoom: MapZoom.Minimap,
                    title: State.title,
                    subtitle: State.text)
                : Element.Null;

            [SapTarget(typeof(RemoteTableHandle<EventContext, LocationState>.UpdateEventHandler))]
            private void LocationState_OnUpdate(EventContext context, LocationState oldRow, LocationState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(BuildingState buildingState)
            {
                if (buildingState == null || !BuildingMapIconDesc.TryGet(buildingState.BuildingDescriptionId, out var mapIcon))
                {
                    return;
                }

                SetIconAddress(mapIcon.IconAddress);
                SetTitle(mapIcon.Title);
                SetText(mapIcon.Text);
            }

            private async void Setup(LocationState locationState)
            {
                if (locationState == null)
                {
                    try
                    {
                        locationState = (await SpacetimeService.conn.Db.LocationState.RemoteQuery($"WHERE entity_id = {Props.entityId}")).FirstOrDefault();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }

                SetHexTile(locationState?.SmallHexTileCoordinates ?? default);
            }
        }

        [RishValueType]
        public struct BuildingTrackerProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct BuildingTrackerState
        {
            public SmallHexTile hexTile;
            public RishString iconAddress;
            public RishString title;
            public RishString text;
        }
    }
}