using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        public partial class ExtraInfo : RishElement<ExtraInfoProps, ExtraInfoState>, IMountingListener, IPropsListener
        {
            private WaystoneState Waystone { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate += OnRegionPopulationUpdate;
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate += OnTeleportationEnergyUpdate;

                Setup(TeleportationEnergyState.Get(Player.LocalEntityId));

                SetPlayerRegionIndex(Player.Local.LargeHexTileCoordinates.Region.ToRegionIndex());
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate -= OnRegionPopulationUpdate;
                SpacetimeService.conn.Db.TeleportationEnergyState.OnUpdate -= OnTeleportationEnergyUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Waystone = SharedState.GetWaystone(Props.entityId);
                Waystone.OnDirty += OnDirty;
                InitialSetup();
                Setup(SpacetimeService.global.Db.RegionPopulationInfo.RegionId.Find(State.regionIndex));
            }
            void IPropsListener.PropsWillChange()
            {
                Waystone.OnDirty -= OnDirty;
            }

            protected override Element Render() => VStack.Create(
                gap: 3,
                children: new Children
                {
                    H5.Create(
                        className: new ClassName
                        {
                            "alpha-50",
                            "text-center"
                        },
                        text: $"{{0}} (R{{1}})|~{State.regionName}|~{State.regionIndex}"),
                    H4.Create(className: "text-center", text: State.claimName, skipI18N: true),
                    State.playerRegionIndex != State.regionIndex && State.queueSize > 0
                        ? BadgeLabel.Create(
                            badge: SmallBadgeProps.Alert,
                            label: $"{{0}} players in queue|~{State.queueSize}",
                            backgroundFill: true)
                        : Element.Null,
                    RTL.Create(size: RTL.Size.S600, details: 4),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            HStack.Create(
                                className: "align-items-center",
                                gap: 3,
                                children: new Children
                                {
                                    P.Create(text: $"{{0}} Hexes Away|~{State.distanceToPlayer}"),
                                    FlexibleRTL.Create(className: "flex-grow-1"),
                                    H6.Create(text: $"+{{0}}|~{State.distanceCost:0.##}")
                                }),
                            HStack.Create(
                                className: "align-items-center",
                                gap: 3,
                                children: new Children
                                {
                                    P.Create(text: $"{{0}}% Inventory Filled|~{(State.inventoryProportion * 100):0.##}"),
                                    FlexibleRTL.Create(className: "flex-grow-1"),
                                    H6.Create(text: $"x{{0}}|~{State.inventoryCost:0.##}")
                                })
                        }),
                    Square.Create(
                        className: State.canTeleport
                            ? new ClassName
                            {
                                "themed",
                                "tint-azure--10",
                                "text-azure"
                            }
                            : new ClassName
                            {
                                "tint-red--10",
                                "text-red"
                            },
                        radius: 2,
                        children: HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "align-self-center",
                                "p-2"
                            },
                            gap: 2,
                            children: new Children
                            {
                                P.Create(text: "Cost"),
                                IconLabel.Create(icon: BasicIcons.Teleport, iconSize: 2, label: $"{State.energyCost}"),
                                P.Create(text: "to Teleport")
                            })),
                    State.canTeleport
                        ? Element.Null
                        : P.Create(
                            className: new ClassName
                            {
                                "text-center",
                                "text-red"
                            },
                            text: "You do not have enough energy.")
                });

            private void InitialSetup()
            {
                SetClaimName(Waystone.ClaimName);
                SetRegionIndex(Waystone.RegionIndex);
                SetRegionName(Waystone.RegionName);
                OnDirty();
            }
            private void OnDirty()
            {
                SetDistanceToPlayer(Waystone.DistanceToPlayer);
                SetDistanceCost(Waystone.DistanceCost);
                SetInventoryCost(Waystone.InventoryCost);
                SetInventoryProportion(Waystone.PlayerInventoryProportion);
                SetEnergyCost(Waystone.TeleportCost);
            }

            private void OnTeleportationEnergyUpdate(EventContext ctx, TeleportationEnergyState oldValue, TeleportationEnergyState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                Setup(newValue);
            }

            private void OnRegionPopulationUpdate(Global.EventContext ctx, Global.RegionPopulationInfo oldValue, Global.RegionPopulationInfo newValue)
            {
                if (newValue.RegionId != State.regionIndex) return;

                Setup(newValue);
            }

            private void Setup(TeleportationEnergyState state) => SetPlayerEnergy(state?.Energy ?? 0);

            private void Setup(Global.RegionPopulationInfo state) => SetQueueSize(state?.PlayersInQueue ?? 0);
        }

        [RishValueType]
        public struct ExtraInfoProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct ExtraInfoState
        {
            public byte playerRegionIndex;
            public RishString claimName;
            public byte regionIndex;
            public RishString regionName;
            public int distanceToPlayer;
            public float distanceCost;
            public float inventoryProportion;
            public float inventoryCost;
            public int energyCost;
            public float playerEnergy;
            public uint queueSize;

            public bool canTeleport => energyCost < playerEnergy;
        }
    }
}