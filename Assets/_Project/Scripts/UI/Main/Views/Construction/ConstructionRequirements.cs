using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ConstructionRequirements : RishElement<ConstructionRequirementsProps, ConstructionRequirementsState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnUpdate += OnProjectSiteUpdate;
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnUpdate -= OnProjectSiteUpdate;
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupMaterialsQuantities(ProjectSiteState.Get(Props.entityId));
            SetupCanAddMaterials(Player.Local.Inventory);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var heading = HStack.Create(
                className: "align-items-center",
                children: new Children
                {
                    H5.Create(
                        className: new ClassName {
                            "flex-grow-1",
                            "text-middle-left"
                        },
                        text: "Materials"),
#if !BITCRAFT_PRODUCTION
                    CheatModes.IsGameMaster ? SmallButton.Create(action: () => SpacetimeService.conn.Reducers.CheatProjectSiteAddAllMaterials(Props.entityId), label: "Cheat All", disabled: !State.materialsFulfilled) : Element.Null,
#endif
                    SmallButton.Create(action: AddAll, label: "Add All", disabled: State is { materialsFulfilled: false, canAddMaterials: false })
                });
            var materialsEntities = new Children();
            var materialIndex = 0;
            foreach (var itemRequirement in Props.items)
            {
                var badge = itemRequirement.quantity == State.quantities[materialIndex] ? ItemBadges.Sufficient : ItemBadges.None;
                materialsEntities.Add(Material.Create((ulong)materialsEntities.Count, frame: ItemConcept.Create(id: itemRequirement.id, badges: badge), quantity: State.quantities[materialIndex++], target: itemRequirement.quantity));
            }
            foreach (var cargoRequirement in Props.cargos)
            {
                var badge = cargoRequirement.quantity == State.quantities[materialIndex] ? CargoBadges.Sufficient : CargoBadges.None;
                materialsEntities.Add(Material.Create((ulong)materialsEntities.Count, frame: CargoConcept.Create(id: cargoRequirement.id, badges: badge), quantity: State.quantities[materialIndex++], target: cargoRequirement.quantity));
            }
            var materials = Grid.Create(
                gap: 2,
                children: materialsEntities);
            var tool = Props.toolTier > 0
                ? HStack.Create(
                    className: "align-items-center",
                    children: new Children
                    {
                        H5.Create(
                            className: new ClassName {
                                "flex-grow-1",
                                "text-middle-left"
                            },
                            text: "Tool"),
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                Icon.Create(size: 2, symbol: BasicIcons.Tool),
                                P.Create(text: $"{{0}} {{1}}|~{TierFormat.LongName(Props.toolTier)}|~{ToolTypeDesc.Get(Props.toolType).Name}"),
                                Props.toolFulfilled
                                    ? SmallBadge.Acquired
                                    : SmallBadge.Insufficient
                            })
                    })
                : Element.Null;

            var skill = Element.Null;
            if (Props.skillId != 0)
            {
                var skillDesc = SkillDesc.Get(Props.skillId);
                var icon = Props.yield == 0f
                    ? SmallBadge.Insufficient
                    : Props.yield >= 1f
                        ? SmallBadge.Acquired
                        : SmallBadge.Slow;

                skill = HStack.Create(
                    className: "align-items-center",
                    children: new Children
                    {
                        H5.Create(
                            className: new ClassName {
                                "flex-grow-1",
                                "text-middle-left"
                            },
                            text: "Skill"),
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                Icon.Create(size: 2, symbol: skillDesc.IconAssetName),
                                P.Create(text: $"Lv. {{0}} {{1}}|~{Props.skillLevel}|~{skillDesc.Name}"),
                                icon,
                            })
                    });
            }

            var content = VStack.Create(
                gap: 3,
                children: new Children
                {
                    heading,
                    materials,
                    tool.IsValid
                        ? FlexibleRTL.Create()
                        : Element.Null,
                    tool,
                    skill
                });

            return DropArea<UIPocketKey>.Create(
                dropAction: OnDrop,
                canDropAction: CanDrop,
                content: SimpleContainer.Create(className: "p-4", content: content),
                hoveredAcceptedContent: SimpleContainer.Create(className: "p-4", content: content, color: SimpleContainer.Color.Green),
                hoveredRejectedContent: SimpleContainer.Create(className: "p-4", content: content, color: SimpleContainer.Color.Red));
        }

        // TODO: This should be in a separate file
        private partial class Material : RishElement<MaterialProps>
        {
            protected override Element Render() => VStack.Create(
                gap: 2,
                className: "align-items-center",
                children: new Children { Props.frame, H6.Create(text: $"{{0}}/{{1}}|~{Props.quantity}|~{Props.target}") });
        }

        [RishValueType]
        public struct MaterialProps
        {
            public Element frame;
            public int quantity;
            public int target;
        }

        private void OnProjectSiteUpdate(EventContext dbEvent, ProjectSiteState oldValue, ProjectSiteState newValue)
        {
            if (newValue.EntityId != Props.entityId)
            {
                return;
            }

            SetupMaterialsQuantities(newValue);
        }

        private void SetupMaterialsQuantities(ProjectSiteState projectSite)
        {
            if (projectSite == null)
            {
                return;
            }

            using (ManagedContext.New())
            {
                var materialsFulfilled = true;

                var quantities = new RishList<int>();
                foreach (var itemRequirement in Props.items)
                {
                    var added = false;
                    foreach (var stack in projectSite.Items)
                    {
                        if (stack.ItemId != itemRequirement.id)
                        {
                            continue;
                        }

                        quantities.Add(stack.Quantity);

                        if (materialsFulfilled && stack.Quantity <= itemRequirement.quantity)
                        {
                            materialsFulfilled = false;
                        }

                        added = true;

                        break;
                    }

                    if (!added)
                    {
                        quantities.Add(0);
                    }
                }

                foreach (var cargoRequirement in Props.cargos)
                {
                    var added = false;
                    foreach (var stack in projectSite.Cargos)
                    {
                        if (stack.ItemId != cargoRequirement.id)
                        {
                            continue;
                        }

                        quantities.Add(stack.Quantity);

                        if (materialsFulfilled && stack.Quantity <= cargoRequirement.quantity)
                        {
                            materialsFulfilled = false;
                        }

                        added = true;

                        break;
                    }

                    if (!added)
                    {
                        quantities.Add(0);
                    }
                }

                SetMaterialsFulfilled(materialsFulfilled);
                SetQuantities(quantities);
            }
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (State.materialsFulfilled || newValue.OwnerEntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupCanAddMaterials(newValue);
        }

        private void SetupCanAddMaterials(InventoryState inventory)
        {
            var materialIndex = 0;
            foreach (var itemRequirement in Props.items)
            {
                var quantity = State.quantities[materialIndex++];
                var target = itemRequirement.quantity;

                if (quantity < target)
                {
                    if (inventory.QuantityOfItem(itemRequirement.id) > 0)
                    {
                        SetCanAddMaterials(true);
                        return;
                    }
                }
            }

            var cargoId = inventory.GetCargoPockets()?.FirstOrDefault()?.Contents?.ItemId;
            if (cargoId is > 0)
            {
                foreach (var cargoRequirement in Props.cargos)
                {
                    var quantity = State.quantities[materialIndex++];
                    var target = cargoRequirement.quantity;

                    if (quantity < target)
                    {
                        if (cargoRequirement.id == cargoId)
                        {
                            SetCanAddMaterials(true);
                            return;
                        }
                    }
                }
            }

            SetCanAddMaterials(false);
        }

        private void AddAll()
        {
            if (!ProjectSiteState.TryGet(Props.entityId, out var projectSiteState))
            {
                return;
            }

            var requiredItemStacks = new List<ItemStack>();

            var materialIndex = 0;
            foreach (var itemRequirement in Props.items)
            {
                var quantity = State.quantities[materialIndex++];
                var target = itemRequirement.quantity;

                var requiredAmount = target - quantity;

                if (requiredAmount > 0)
                {
                    requiredItemStacks.Add(new ItemStack { ItemId = itemRequirement.id, Quantity = requiredAmount, ItemType = ItemType.Item });
                }
            }
            foreach (var cargoRequirement in Props.cargos)
            {
                var quantity = State.quantities[materialIndex++];
                var target = cargoRequirement.quantity;

                var requiredAmount = target - quantity;

                if (requiredAmount > 0)
                {
                    requiredItemStacks.Add(new ItemStack { ItemId = cargoRequirement.id, Quantity = requiredAmount, ItemType = ItemType.Cargo });
                }
            }

            var inventories = InventoryState.GetNearbyPlayerInventories(Player.Local, projectSiteState);
            var pockets = inventories.SelectMany(x => x.ExtractPockets(requiredItemStacks, Player.LocalEntityId)).ToList();

            RequestManager.Shared.AddProjectMaterials(Props.entityId, pockets);
        }

        private bool CanDrop(UIPocketKey pocket)
        {
            var itemId = 0;
            switch (pocket.type)
            {
                case UIPocketKey.Type.PlayerInventory:
                    var content = Player.Local.Inventory.GetPocketContents(pocket.index);
                    itemId = content.ItemId;
                    break;
                case UIPocketKey.Type.Storage:
                    var inventory = InventoryState.Get(pocket.inventoryEntityId);
                    itemId = inventory.Pockets[pocket.index].Contents.ItemId;
                    break;
                default:
                    return false;
            }
            var projectSite = ProjectSiteState.Get(Props.entityId);
            if (pocket.IsCargo)
            {
                return projectSite.NeedsQuantityOfCargo(itemId) > 0;
            }
            return projectSite.NeedsQuantityOfItem(itemId) > 0;
        }

        private void OnDrop(UIPocketKey pocket) => RequestManager.Shared.AddProjectMaterials(Props.entityId, new List<PocketKey> { pocket });
    }

    [RishValueType]
    public struct ConstructionRequirementsProps
    {
        public ulong entityId;
        public RishList<ConstructionModal.Material> items;
        public RishList<ConstructionModal.Material> cargos;
        public int toolType;
        public int toolTier;
        public int skillId;
        public int skillLevel;
        public bool toolFulfilled;
        public float yield;
    }

    [RishValueType]
    public struct ConstructionRequirementsState
    {
        public bool materialsFulfilled;
        public bool canAddMaterials;
        public RishList<int> quantities;
    }
}