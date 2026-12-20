using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Modals
    {
        public partial class Interior : RishElement<InteriorProps>
        {
            protected override Element Render()
            {
                if (TradeSessionState.TryGet(Props.entityId, out _))
                {
                    return TradeModal.Create(key: Props.entityId, tradeSessionId: Props.entityId);
                }

                if (ProjectSiteState.TryGet(Props.entityId, out _))
                {
                    return ConstructionModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (DroppedInventoryState.TryGet(Props.entityId, out _))
                {
                    return DroppedInventoryModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (LootChestState.TryGet(Props.entityId, out _))
                {
                    return ChestModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (DeployableStateV2.TryGet(Props.entityId, out var deployable))
                {
                    if (DeployableDesc.TryGet(deployable.DeployableDescriptionId, out var desc) && desc.Barter > 0)
                    {
                        return ShopModal.Create(
                            key: Props.entityId,
                            type: ShopModal.ShopType.Deployable,
                            isOwner: deployable.OwnerId == Player.LocalEntityId,
                            entityId: Props.entityId);
                    }

                    if (Global.EmpireSiegeEngineState.TryGet(Props.entityId, out _))
                    {
                        return WatchtowerModal.SiegeEngineModal.Create(key: Props.entityId, entityId: Props.entityId);
                    }

                    return DeployableModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (!BuildingState.TryGet(Props.entityId, out var building))
                {
                    return Element.Null;
                }

                var description = building.Description;

                if (description.HasCategory(BuildingCategory.RecoveryChest))
                {
                    return LostItemsModal.Create(key: Props.entityId, buildingEntityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Wall) || description.HasCategory(BuildingCategory.AncientRuins))
                {
                    return Element.Null;
                }

                if (description.HasCategory(BuildingCategory.PlayerHousing))
                {
                    return PlayerHousingModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.ClaimTotem))
                {
                    return ClaimInteriorModal.Create(key: Props.entityId, buildingEntityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Waystone) || description.HasCategory(BuildingCategory.OneWayWaystone))
                {
                    return WaystoneModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.RentTerminal))
                {
                    return RentalTerminalModal.Create(key: Props.entityId, buildingEntityId: Props.entityId);
                }
                if (description.HasCategory(BuildingCategory.TownMarket))
                {
                    return MarketplaceModal.Create(key: Props.entityId, entityId: Props.entityId);
                }
                if (description.HasCategory(BuildingCategory.TradingPost))
                {
                    return ShopModal.Create(
                        key: Props.entityId,
                        entityId: Props.entityId,
                        type: ShopModal.ShopType.TradingPost,
                        forceMarketMode: false);
                }

                if (description.HasCategory(BuildingCategory.Watchtower))
                {
                    return WatchtowerModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Crafting))
                {
                    return CraftingModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.EmpireFoundry))
                {
                    return FoundryModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Barter))
                {
                    // This takes care of rental permissions and default non-members
                    var isOwner = ClaimState.CanInteractWithTile(GameState.Coordinates(Props.entityId), ClaimPermission.Usage);
                    if (isOwner)
                    {
                        // Check for co-owner role if not part of a rental
                        var dimension = SpacetimeService.conn.Db.DimensionDescriptionState.DimensionId.Find(Player.Local.FloatCoordinates.Dimension);
                        if (dimension == null || SpacetimeService.conn.Db.RentState.DimensionNetworkId.Find(dimension.DimensionNetworkEntityId) == null)
                        {
                            var claim = ClaimState.Get(building.ClaimEntityId);
                            if (claim != null)
                            {
                                var playerPermissions = claim.GetClaimMemberPermissions(Player.LocalEntityId);
                                isOwner = playerPermissions.HasFlag(ClaimMemberPermissionsCode.CoOwner);
                            }
                        }
                    }

                    var npc = SpacetimeService.conn.Db.NpcState.BuildingEntityId.Filter(Props.entityId).FirstOrDefault();
                    var forceMarketMode = false;

                    // Override the building type description if the NPC is marked as the market mode.
                    // https://www.notion.so/clockworklabs/In-TravelerDesc-add-a-bool-for-whether-their-trades-render-as-market-mode-instead-of-barter-10b9236d089780b2b680fe3d4a2e4266
                    if (npc != null)
                    {
                        var travelerDesc = NpcDesc.FindByNpcType(npc.NpcType);

                        if (travelerDesc.ForceMarketMode)
                        {
                            forceMarketMode = true;
                        }
                    }

                    return ShopModal.Create(
                        key: Props.entityId,
                        type: ShopModal.ShopType.BarterStall,
                        isOwner: isOwner,
                        forceMarketMode: forceMarketMode,
                        entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Storage))
                {
                    return StorageModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Bank) || description.HasCategory(BuildingCategory.RegionalBank))
                {
                    return StorageModal.Create(key: Props.entityId, entityId: Props.entityId, isPersonal: true);
                }

                if (description.HasCategory(BuildingCategory.TerrraformingBase))
                {
                    return DigSiteModal.Create(key: Props.entityId, buildingId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Sign))
                {
                    return SignModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                if (description.HasCategory(BuildingCategory.Infrastructure))
                {
                    return InfrastructureModal.Create(key: Props.entityId, entityId: Props.entityId);
                }

                return Element.Null;
            }
        }

        [RishValueType]
        public struct InteriorProps
        {
            public ulong entityId;
        }
    }
}