using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRentalsTab
    {
        // TODO: We need to refactor this class. Get rid of Dirty() and add TileState
        public partial class Tile : RishElement<TileProps>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.RentState.OnUpdate += OnRentUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.RentState.OnUpdate -= OnRentUpdate;
            }

            protected override Element Render()
            {
                var rent = SpacetimeService.conn.Db.RentState.EntityId.Find(Props.entityId);
                var claimDesc = ClaimState.Get(Props.claimEntityId);
                if (rent == null || claimDesc == null) return Element.Null;

                var rentDimensionNetworkId = rent.DimensionNetworkId;
                var portalEntityId = SpacetimeService.conn.Db.DimensionNetworkState.EntityId.Find(rentDimensionNetworkId).BuildingId;
                var portalBuilding = SpacetimeService.conn.Db.BuildingState.EntityId.Find(portalEntityId);
                var rentBuildingDesc = SpacetimeService.conn.Db.BuildingDesc.Id.Find(portalBuilding.BuildingDescriptionId);

                return SimpleContainer.Create(
                    className: "p-4",
                    content: HStack.Create(
                        className: new ClassName
                        {
                            "w-100",
                            "align-items-center"
                        },
                        gap: 3,
                        children: new Children
                        {
                            Image.Create(className: "claim-rent-tile-img", spriteAddress: rentBuildingDesc.IconAssetName),
                            CreateBuildingStatusElement(claimDesc, rent, rentBuildingDesc),
                            rent.EvictionTimestamp.HasValue ? Element.Null : CreateCostMetricsElement(claimDesc, rent),
                            CreateButtonElement(claimDesc, rent)
                        }));
            }

            [RequiresManagedContext]
            private Element CreateBuildingStatusElement(ClaimState claimDesc, RentState rent, BuildingDesc rentBuildingDesc)
            {
                var isListed = rent.Active;
                var renterEntityId = isListed && rent.WhiteList.Count > 0 ? rent.WhiteList[0] : 0;
                var isRented = renterEntityId != 0;
                var renter = claimDesc.GetMemberEntry(renterEntityId);
                var renterName = isRented ? renter.UserName : "";

                var buildingName = rentBuildingDesc.Name;

                var underEviction = rent.EvictionTimestamp.HasValue;
                var evictedText = $"{{0}} to vacate if evicted|~{TimeFormat.Short(86400)}";
                if (underEviction)
                {
                    var evictionEndTime = (long)rent.EvictionTimestamp.Value.MicrosecondsSinceUnixEpoch / 1000;
                    evictedText = $"{{0}} left before eviction|~{TimeFormat.Short((evictionEndTime - ServerTime.CurrentTime) / 1000)}";
                }


                return VStack.Create(
                    gap: 2,
                    className: new ClassName
                    {
                        "rent-tile-building-status",
                        "align-items-md-start"
                    },
                    children: new Children
                    {
                        H5.Create(text: buildingName),
                        BadgeLabel.Create(
                            badge: isRented && !underEviction
                                ? SmallBadgeProps.Equipped
                                : isListed && !underEviction
                                    ? SmallBadgeProps.Sufficient
                                    : SmallBadgeProps.Insufficient,
                            label: underEviction ? "Being Evicted" : (isRented ? renterName : (isListed ? "Listed" : "Unlisted"))),

                        //note: Time to Vacate if Evict Always 24 hours for Release 5.0
                        P.Create(text: evictedText)
                    });
            }

            [RequiresManagedContext]
            private Element CreateCostMetricsElement(ClaimState claimDesc, RentState rent)
            {
                var playerPermissions = claimDesc.GetClaimMemberPermissions(Player.LocalEntityId);
                var isCoOwner = playerPermissions >= ClaimMemberPermissionsCode.CoOwner;
                var isListed = rent.Active;
                var renterEntityId = isListed && rent.WhiteList.Count > 0 ? rent.WhiteList[0] : 0;
                var isRented = renterEntityId != 0;

                //Initial Required Deposit Always 2x of the Rent Price Per Day.
                var coinDeposit = (int)(rent.DailyRent * 2);
                var evictionCompensation = rent.DailyRent * ParametersDesc.Values.RentEvictionCompensation;

                var costText = isCoOwner && isRented ? $"{{0}} Eviction Fee|~{evictionCompensation}" : $"{{0}} Deposit|~{coinDeposit}";
                return HStack.Create(
                    className: new ClassName()
                    {
                        "align-items-md-start",
                        "rent-tile-cost-metrics",
                    },
                    gap: 2,
                    children: new Children
                    {
                        Image.Create(className: "claim-rental-tile-coin", spriteAddress: "Items/HexCoin"),
                        VStack.Create(
                            gap: 2,
                            className: new ClassName()
                            {
                                "align-items-center",
                                "text-middle-center",
                            },
                            children: new Children
                            {
                                H6.Create(text: $"{{0}} / Day|~{rent.DailyRent}"),
                                P.Create(text: costText)
                            })
                    });
            }

            [RequiresManagedContext]
            private Element CreateButtonElement(ClaimState claimDesc, RentState rent)
            {
                if (rent.EvictionTimestamp.HasValue)
                {
                    return Element.Null;
                }

                var playerPermissions = claimDesc.GetClaimMemberPermissions(Player.LocalEntityId);
                var isCoOwner = playerPermissions >= ClaimMemberPermissionsCode.CoOwner;

                var isListed = rent.Active;
                var renterEntityId = isListed && rent.WhiteList.Count > 0 ? rent.WhiteList[0] : 0;
                var isRented = renterEntityId != 0;

                //rented
                if (isCoOwner)
                {
                    if (isRented)
                    {
                        // Terminate instead of Evict if it's yours
                        if (renterEntityId == Player.LocalEntityId)
                        {
                            return SmallButton.Create(className: "rent-tile-button", label: "Terminate", action: StartTerminateRental);
                        }
                        //todo if being evicted, don't show?
                        return SmallButton.Create(className: "rent-tile-button", label: "Evict Renter", action: EvictTenant);
                    }

                    return VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            isListed ? SmallButton.Create(className: "rent-tile-button", label: "Unlist", action: UnlistRental) :
                                        SmallButton.Create(className: "rent-tile-button", label: "List", action: ListRental),
                            SmallButton.Create(className: "rent-tile-button", label: "Rent", action: RentRental)
                        }
                    );
                }

                if (isRented &&
                    renterEntityId == Player.LocalEntityId)
                {
                    return SmallButton.Create(className: "rent-tile-button", label: "Terminate", action: StartTerminateRental);
                }

                if (isListed)
                {
                    return SmallButton.Create(className: "rent-tile-button", label: "Rent", action: RentRental);
                }

                //note: probably not going to happen since the opening will be filtered out previously
                return Element.Null;
            }

            private void ListRental() => RequestManager.Shared.RentAddListing(Props.entityId);
            private void UnlistRental() => RequestManager.Shared.RentUnlist(Props.entityId);
            private void RentRental() => RequestManager.Shared.RentPurchase(Props.entityId);

            private void StartTerminateRental()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(TerminateOverlay.Create(
                        entityId: Props.entityId,
                        closeOverlayAction: CloseOverlay));
                }
            }

            private void EvictTenant()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(EvictOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: Props.entityId,
                        closeOverlayAction: CloseOverlay));
                }
            }

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);
            private void CloseOverlay() => OnOverlay(Element.Null);

            private void OnRentUpdate(EventContext dbEvent, RentState oldValue, RentState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Dirty();
            }
        }

        [RishValueType]
        public struct TileProps
        {
            public ulong claimEntityId;
            public ulong entityId;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }
    }
}