using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlaceablesTrackers
    {
        public partial class Tracker : RishElement<PlaceableTrackerProps>
        {
            protected override Element Render()
            {
                var placeableDescription = Props.entityId <= 0 ? null : SpacetimeService.conn.Db.PlaceableDesc.Id.Find(Props.placeableId);
                if (placeableDescription == null)
                {
                    return Element.Null;
                }

                return CircularTracker.Create(
                    layer: 8,
                    trackingEntityId: Props.entityId,
                    hexTile: Props.hexTile,
                    detailedMapZoom: MapZoom.Mid.To(MapZoom.VeryClose) | MapZoom.Minimap,
                    miniMapZoom: MapZoom.VeryFar.To(MapZoom.MidFar),
                    normalColor: "royal",
                    hoveredColor: "lavender",
                    pressedColor: "raisin",
                    icon: BasicIcons.Drop,
                    title: placeableDescription.Name);
            }
        }

        [RishValueType]
        public struct PlaceableTrackerProps
        {
            public ulong entityId;
            public int placeableId;
            public SmallHexTile hexTile;
        }
    }
}