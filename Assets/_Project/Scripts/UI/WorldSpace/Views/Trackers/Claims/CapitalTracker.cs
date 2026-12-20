using BitCraft.Internationalization;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class CapitalTracker : RishElement<CapitalTrackerProps>
        {
            protected override Element Render() => Props.show
                ? CommonTracker.Create(
                    entityId: Props.entityId,
                    buildingEntityId: Props.buildingEntityId,
                    layer: 5,
                    hexTile: Props.hexTile,
                    name: I18N.DontLocalize(Props.name),
                    tier: Props.tier,
                    subtitle: $"Capital of {{0}}|~{I18N.DontLocalize(Props.empireName)}",
                    isLocalPlayerHome: Props.isLocalPlayerHome,
                    isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                    waystoneEntityId: Props.waystoneEntityId,
                    waystoneHexTile: Props.waystoneHexTile,
                    discovered: Props.discovered,
                    detailed: Tracker.Centered(
                        zoom: MapZoom.VeryFar.To(MapZoom.VeryClose),
                        normal: CapitalTrackerContent.Create(
                            state: MapTrackerState.Normal,
                            supplied: Props.supplied,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor,
                            tier: Props.tier,
                            isLocalPlayerHome: Props.isLocalPlayerHome,
                            isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                            hasWaystone: Props.hasWaystone,
                            discovered: Props.discovered),
                        hovered: CapitalTrackerContent.Create(
                            state: MapTrackerState.Hovered,
                            supplied: Props.supplied,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor,
                            tier: Props.tier,
                            isLocalPlayerHome: Props.isLocalPlayerHome,
                            isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                            hasWaystone: Props.hasWaystone,
                            discovered: Props.discovered),
                        pressed: CapitalTrackerContent.Create(
                            state: MapTrackerState.Pressed,
                            supplied: Props.supplied,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor,
                            tier: Props.tier,
                            isLocalPlayerHome: Props.isLocalPlayerHome,
                            isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                            hasWaystone: Props.hasWaystone,
                            discovered: Props.discovered)),
                    mini: Tracker.Centered(
                        zoom: MapZoom.Minimap,
                        normal: CapitalTrackerContent.Create(
                            mini: true,
                            state: MapTrackerState.Normal,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor),
                        hovered: CapitalTrackerContent.Create(
                            mini: true,
                            state: MapTrackerState.Hovered,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor),
                        pressed: CapitalTrackerContent.Create(
                            mini: true,
                            state: MapTrackerState.Pressed,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor)))
                : Element.Null;
        }

        [RishValueType]
        public struct CapitalTrackerProps
        {
            public ulong entityId;
            public ulong buildingEntityId;
            public bool show;
            public SmallHexTile hexTile;
            public RishString name;
            public bool supplied;
            public RishString empireName;
            public Color empirePrimaryColor;
            public Color empireSecondaryColor;
            public Tier tier;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
            public ulong waystoneEntityId;
            public SmallHexTile waystoneHexTile;
            public bool discovered;

            public bool hasWaystone => waystoneEntityId > 0;
        }
    }
}