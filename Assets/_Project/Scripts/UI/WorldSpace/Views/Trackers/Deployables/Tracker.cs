using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DeployablesTrackers
    {
        public partial class Tracker : RishElement<DeployableTrackerProps>
        {
            protected override Element Render()
            {
                if (Props.entityId <= 0 || !DeployableDesc.TryGet(Props.deployableId, out var deployableDescription))
                {
                    return Element.Null;
                }

                return CircularTracker.Create(
                    layer: 7,
                    trackingEntityId: Props.entityId,
                    hexTile: Props.hexTile,
                    detailedMapZoom: MapZoom.Mid.To(MapZoom.VeryClose) | MapZoom.Minimap,
                    miniMapZoom: MapZoom.VeryFar.To(MapZoom.MidFar),
                    normalColor: "royal",
                    hoveredColor: "lavender",
                    pressedColor: "raisin",
                    // infoMapZoom: MapZoom.MaxZoomIn,
                    icon: deployableDescription.DeployableType switch
                    {
                        DeployableType.Cart => BasicIcons.Wheel,
                        DeployableType.Mount => BasicIcons.Mount,
                        DeployableType.Stall => BasicIcons.Stall,
                        DeployableType.Cache => BasicIcons.Cache,
                        DeployableType.Boat => BasicIcons.Ship
                    },
                    title: deployableDescription.Name);
            }
        }

        [RishValueType]
        public struct DeployableTrackerProps
        {
            public ulong entityId;
            public int deployableId;
            public SmallHexTile hexTile;
        }
    }
}