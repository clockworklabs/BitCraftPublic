using BitCraft.Spacetime;
using RishUI;
using System;

namespace BitCraft.UI.Randy
{
    public partial class ClaimStatusTab : RishElement<ClaimStatusTabProps, ClaimStatusTabState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += OnClaimStateUpdate;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ClaimLocalState.OnUpdate -= OnClaimStateUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupClaimState(ClaimLocalState.Get(Props.claimEntityId));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var permissions = Props.localPlayerPermissions;
            var canTakeOwnership = !Props.isLocalPlayerOwner;
            if (Props.isLocalPlayerMember)
            {
                // Show "Take Ownership" if there is less than the amount of days of supplies that match your rank
                var supplyTimeSecs = ParametersDesc.Values.MemberTakeOwnershipSupplyTime;
                if (permissions.HasFlag(ClaimMemberPermissionsCode.CoOwner))
                {
                    supplyTimeSecs = ParametersDesc.Values.CoOwnerTakeOwnershipSupplyTime;
                }
                else if (permissions.HasFlag(ClaimMemberPermissionsCode.Officer))
                {
                    supplyTimeSecs = ParametersDesc.Values.OfficerTakeOwnershipSupplyTime;
                }
                var tickSecs = ParametersDesc.Values.BuildingDecayTickMillis / 1000;
                var ticks = (supplyTimeSecs + tickSecs - 1) / tickSecs;
                var threshold = State.maintenance * ticks;
                canTakeOwnership &= Props.suppliesCount <= threshold;
            }
            else
            {
                canTakeOwnership &= (Props.suppliesCount <= 0f || Props is { isLocalPlayerMember: true, claimOwnerEntityId: 0 });
            }

            return VStack.Create(
                className: "claim-active-tab",
                gap: 4,
                children: new Children
                {
                    Props.isLocalPlayerMember
                        ? VStack.Create(
                            key: 1,
                            gap: 2,
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "justify-content-between",
                                        "align-items-center"
                                    },
                                    children: new Children
                                    {
                                        H5.Create(text: "Your Authorization"),
                                        SmallButton.Create(
                                            label: "Leave Claim",
                                            type: SmallButton.Type.Secondary,
                                            action: LeaveClaim)
                                    }),
                                Authorization.Create(key: 1, icon: BasicIcons.Armor, label: "Officer", hasPermission: permissions.HasFlag(ClaimMemberPermissionsCode.Officer)),
                                Authorization.Create(key: 2, icon: BasicIcons.Store, label: "Storage", hasPermission: permissions.HasFlag(ClaimMemberPermissionsCode.StorageAuthorization)),
                                Authorization.Create(key: 3, icon: BasicIcons.Durability, label: "Build", hasPermission: permissions.HasFlag(ClaimMemberPermissionsCode.BuildingAuthorization))
                            })
                        : Element.Null,
                    VStack.Create(
                        key: 2,
                        gap: 2,
                        children: new Children
                        {
                            H5.Create(text: "Statistics"),
                            Stat.Create(key: 1, icon: BasicIcons.Claim, label: "Claim Tier", value: $"Tier {{0}}|~{Props.tier}"),
                            Stat.Create(key: 2, icon: BasicIcons.User, label: "Members", value: $"{{0}}/{{1}}|~{Props.membersCount}|~{Props.membersMax}"),
                            Stat.Create(key: 3, icon: BasicIcons.House, label: "Housing", value: $"{{0}}/{{1}}|~{Props.housingOccupied}|~{Props.housingMax}"),
                            Stat.Create(key: 4, icon: BasicIcons.Hexagon, label: "Total Area", value: $"{{0}}/{{1}}|~{Props.tilesCount}|~{Props.tilesMax}"),
                            SimpleTooltip.Create(content: Stat.Create(key: 5, icon: BasicIcons.Stability, label: "Stability", value: $"{State.rawStability:F4}"), title: "Claim Stability", text: "Average number of adjacent claimed tiles per tile (up to six neighbors). Calculated as total tile neighbors divided by total claim tiles, before the upkeep multiplier is applied. <br><br>The upkeep multiplier stays at x1.00 as long as stability is at or above 5.65.", showTip: true),
                            SimpleTooltip.Create(content: Stat.Create(key: 7, icon: BasicIcons.Stability, label: "Stability Upkeep Multiplier", value: $"x{{0}}|~{State.upkeepMultiplier:F2}"), title: "Stability Upkeep Multiplier", text: "Multiplies the upkeep cost of your claimed tiles. More stable claims have a lower multiplier, with a minimum of x1.00. Building upkeep is added separately.", showTip: true),
                            Stat.Create(key: 6, icon: BasicIcons.Decrease, label: "Upkeep", value: $"-{{0}} supplies/{{1}}|~{State.maintenance}|~{TimeFormat.Short(ParametersDesc.Values.BuildingDecayTickMillis * 0.001f, false, true)}"),
                        }),
                    Props.isLocalPlayerMember || Props.suppliesCount < Props.suppliesPurchaseThreshold
                        ? SuppliesDropContainer.Create(
                            claimEntityId: Props.claimEntityId,
                            buildingEntityId: Props.buildingEntityId,
                            suppliesCount: Props.suppliesCount,
                            suppliesMax: Props.suppliesMax,
                            suppliesPurchaseThreshold: Props.suppliesPurchaseThreshold,
                            suppliesPurchasePrice: Props.suppliesPurchasePrice,
                            maintenance: State.maintenance,
                            treasury: Props.treasury,
                            onOverlay: SappyProps.OnOverlay)
                        : Element.Null,
                    canTakeOwnership
                        ? LargeButton.Create(
                            type: LargeButton.Type.Primary,
                            label: "Take Ownership",
                            action: TakeOwnership)
                        : Element.Null,
    #if !BITCRAFT_PRODUCTION
                    CheatModes.IsGameMaster ? HStack.Create(gap: 3, children: new Children {
                        SmallButton.Create(irreversible: true, action: () => SpacetimeService.conn.Reducers.CheatClaimTotemAddSupplies(Props.claimEntityId, -1000), label: "Cheat -1000 Supplies"),
                        SmallButton.Create(irreversible: true, action: () => SpacetimeService.conn.Reducers.CheatClaimTotemAddSupplies(Props.claimEntityId, 1000), label: "Cheat +1000 Supplies"),
                        SmallButton.Create(irreversible: true, action: () => SpacetimeService.conn.Reducers.CheatClaimTotemAddSupplies(Props.claimEntityId, 100000), label: "Cheat +100,000 Supplies"),
                    }) : Element.Null,
                    CheatModes.IsGameMaster ? HStack.Create(gap: 3, children: new Children {
                        SmallButton.Create(irreversible: true, action: () => SpacetimeService.conn.Reducers.CheatClaimDeleteWalls(Props.claimEntityId), label: "Cheat Destroy Walls")
                    }) : Element.Null
    #endif
                });
        }

        private void LeaveClaim() => RequestManager.Shared.ClaimLeave(Props.claimEntityId);

        private void TakeOwnership() => RequestManager.Shared.ClaimTakeOwnership(Props.claimEntityId);

        private void OnClaimStateUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
        {
            if (newValue.EntityId != Props.claimEntityId) return;

            SetupClaimState(newValue);
        }

        private void SetupClaimState(ClaimLocalState state)
        {
            SetMaintenance((int)(state?.Maintenance ?? 0f));
            SetRawStability(state?.RawStability ?? 0d);
            SetUpkeepMultiplier(state?.UpkeepMultiplier ?? 1f);
        }
    }

    [RishValueType]
    public struct ClaimStatusTabProps
    {
        public ulong claimEntityId;
        public ulong claimOwnerEntityId;
        public ulong buildingEntityId;

        public uint treasury;
        public int tier;
        public int membersCount;
        public int membersMax;
        public int tilesCount;
        public int tilesMax;
        public float suppliesCount;
        public int suppliesPurchaseThreshold;
        public float suppliesPurchasePrice;
        public int suppliesMax;
        public int housingOccupied;
        public int housingMax;

        [IgnoreComparison]
        public Action<Element> onOverlay;

        public ClaimMemberPermissionsCode localPlayerPermissions;

        public bool isLocalPlayerOwner => claimOwnerEntityId == Player.LocalEntityId;
        public bool isLocalPlayerMember => localPlayerPermissions > ClaimMemberPermissionsCode.None;
    }

    [RishValueType]
    public struct ClaimStatusTabState
    {
        public int maintenance;
        public double rawStability;
        public float upkeepMultiplier;
    }
}