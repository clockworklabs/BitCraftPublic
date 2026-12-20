using BitCraft.Internationalization;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class SettlementTracker : RishElement<SettlementTrackerProps>
        {
            protected override Element Render() => Props.show
                ? CommonTracker.Create(
                    entityId: Props.entityId,
                    buildingEntityId: Props.buildingEntityId,
                    layer: 2,
                    hexTile: Props.hexTile,
                    name: I18N.DontLocalize(Props.name),
                    tier: Props.tier,
                    subtitle: $"Aligned with {{0}}|~{I18N.DontLocalize(Props.empireName)}",
                    isLocalPlayerHome: Props.isLocalPlayerHome,
                    isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                    waystoneEntityId: Props.waystoneEntityId,
                    waystoneHexTile: Props.waystoneHexTile,
                    discovered: Props.discovered,
                    detailed: Tracker.BottomAnchored(
                        zoom: (Props.tier >= 3 ? MapZoom.VeryFar : MapZoom.Mid).To(MapZoom.VeryClose),
                        normal: SettlementTrackerContent.Create(
                            state: MapTrackerState.Normal,
                            supplied: Props.supplied,
                            tier: Props.tier,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor,
                            isLocalPlayerHome: Props.isLocalPlayerHome,
                            isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                            hasWaystone: Props.hasWaystone,
                            discovered: Props.discovered),
                        hovered: SettlementTrackerContent.Create(
                            state: MapTrackerState.Hovered,
                            supplied: Props.supplied,
                            tier: Props.tier,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor,
                            isLocalPlayerHome: Props.isLocalPlayerHome,
                            isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                            hasWaystone: Props.hasWaystone,
                            discovered: Props.discovered),
                        pressed: SettlementTrackerContent.Create(
                            state: MapTrackerState.Pressed,
                            supplied: Props.supplied,
                            tier: Props.tier,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor,
                            isLocalPlayerHome: Props.isLocalPlayerHome,
                            isLocalPlayerTeleport: Props.isLocalPlayerTeleport,
                            hasWaystone: Props.hasWaystone,
                            discovered: Props.discovered)),
                    mini: Tracker.BottomAnchored(
                        zoom: MapZoom.Minimap,
                        normal: SettlementTrackerContent.Create(
                            mini: true,
                            state: MapTrackerState.Normal,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor),
                        hovered: SettlementTrackerContent.Create(
                            mini: true,
                            state: MapTrackerState.Hovered,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor),
                        pressed: SettlementTrackerContent.Create(
                            mini: true,
                            state: MapTrackerState.Pressed,
                            primaryColor: Props.empirePrimaryColor,
                            secondaryColor: Props.empireSecondaryColor)))
                : Element.Null;
        }

        [RishValueType]
        public struct SettlementTrackerProps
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