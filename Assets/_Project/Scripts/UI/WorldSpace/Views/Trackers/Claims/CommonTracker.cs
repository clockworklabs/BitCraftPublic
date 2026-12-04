using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class CommonTracker : RishElement<CommonTrackerProps>
        {
            protected override Element Render() => Tracker.Create(
                layer: Props.layer,
                trackingEntityId: Props.buildingEntityId,
                hexTile: Props.hexTile,
                detailed: Props.detailed,
                mini: Props.mini,
                title: Props.name,
                subtitle: Props.subtitle,
                menu: Menu.Create(
                    entityId: Props.entityId,
                    isNeutral: Props.isNeutral,
                    hexTile: Props.hexTile,
                    name: Props.name,
                    subtitle: Props.subtitle,
                    buildingEntityId: Props.buildingEntityId,
                    tier: Props.tier,
                    waystoneEntityId: Props.waystoneEntityId,
                    waystoneHexTile: Props.waystoneHexTile,
                    discovered: Props.discovered,
                    isLocalPlayerHome: Props.isLocalPlayerHome,
                    isLocalPlayerTeleport: Props.isLocalPlayerTeleport),
                offScreenIcon: BasicIcons.Claim);
        }

        [RishValueType]
        public struct CommonTrackerProps
        {
            public ulong entityId;
            public bool isNeutral;
            public ulong buildingEntityId;
            public SmallHexTile hexTile;
            public RishString name;
            public Tier? tier;
            public bool isLocalPlayerHome;
            public bool isLocalPlayerTeleport;
            public ulong waystoneEntityId;
            public SmallHexTile waystoneHexTile;
            public bool discovered;
            public uint layer;
            public TrackerElement detailed;
            public TrackerElement mini;
            public RishString subtitle;
        }
    }
}