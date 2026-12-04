using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class CraftContent : RishElement<CraftContentProps, CraftContentState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                if (Props.craftingRecipeIds.Count > 0)
                {
                    SetSelectedIndex(0);
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (Props.craftingRecipeIds.Count == 0)
                {
                    return Element.Null;
                }

                var craftingRecipeOptions = new RishList<DropdownOption>();
                for (var i = 0; i < Props.craftingRecipeIds.Count; i++)
                {
                    craftingRecipeOptions.Add($"{i + 1}/{Props.craftingRecipeIds.Count} {CraftingRecipeDesc.Get(Props.craftingRecipeIds[i]).GetShortNamePhrase()}");
                }

                return EntityDetailPanel.Create(
                    title: "Craft",
                    children: new Children
                    {
                        Dropdown.Create(
                            options: craftingRecipeOptions,
                            index: State.selectedIndex,
                            action: SetSelectedIndex),
                        CreateRecipeSection("Requirements", new Children
                            {
                                State.skillRequirements.IsValid ? State.skillRequirements : Element.Null,
                                State.toolRequirements.IsValid ? State.toolRequirements : Element.Null,
                                State.buildingRequirement.IsValid ? State.buildingRequirement : Element.Null
                            }, stretchContent: true),
                        State.hasVariedOutputs
                            ? BadgeLabel.Create(
                                badge: SmallBadgeProps.Alert,
                                label: "<style=highlight>Produces varied outputs and quantities</style>",
                                bold: true)
                            : Element.Null,
                        CreateRecipeSection("Materials required", new Children
                            {
                                HStack.Create(
                                    gap: 1,
                                    children: State.inputs)
                            }),
                        CreateRecipeArrow(),
                        CreateRecipeSection("Outputs", new Children
                            {
                                HStack.Create(
                                    gap: 1,
                                    children: State.outputs)
                            })
                    });
            }

            private void SetSelectedIndex(int value)
            {
                using (ManagedContext.New())
                {
                    var craftingRecipeDesc = CraftingRecipeDesc.Get(Props.craftingRecipeIds[value]);

                    var skillRequirements = new Children();
                    foreach (var levelRequirement in craftingRecipeDesc.LevelRequirements)
                    {
                        skillRequirements.Add(SkillRequirement.Create(id: levelRequirement.SkillId,
                            level: levelRequirement.Level));
                    }

                    var toolRequirements = new Children();
                    foreach (var toolRequirement in craftingRecipeDesc.ToolRequirements)
                    {
                        toolRequirements.Add(ToolRequirement.Create(id: toolRequirement.ToolType,
                            tier: toolRequirement.Level));
                    }

                    var buildingRequirement = craftingRecipeDesc.BuildingRequirement != null && craftingRecipeDesc.BuildingRequirement.BuildingType != 0
                        ? BuildingRequirement.Create(typeId: craftingRecipeDesc.BuildingRequirement.BuildingType,
                            tier: craftingRecipeDesc.BuildingRequirement.Tier,
                            entityNavigationAction: OnEntityClicked)
                        : Element.Null;

                    var inputs = new Children();
                    foreach (var itemStack in craftingRecipeDesc.ConsumedItemStacks)
                    {
                        inputs.Add(EntityInstance.Create(
                            type: itemStack.ItemType == ItemType.Item ? EntityType.Item : EntityType.Cargo,
                            id: itemStack.ItemId,
                            quantity: itemStack.Quantity,
                            selectable: itemStack.ItemId != Props.entityId || !Props.entityType.IsEqualTo(itemStack.ItemType),
                            clickAction: OnEntityClicked
                        ));
                    }

                    var outputs = new Children();
                    var hasVariedOutputs = false;

                    foreach (var itemStack in craftingRecipeDesc.CraftedItemStacks)
                    {
                        if (!hasVariedOutputs && itemStack.ItemType == ItemType.Item &&
                            ItemDesc.TryGet(itemStack.ItemId, out var itemDesc) && itemDesc.ItemListId != 0)
                        {
                            hasVariedOutputs = true;
                        }

                        outputs.Add(EntityInstance.Create(
                            type: itemStack.ItemType == ItemType.Item ? EntityType.Item : EntityType.Cargo,
                            id: itemStack.ItemId,
                            quantity: itemStack.Quantity,
                            selectable: itemStack.ItemId != Props.entityId || !Props.entityType.IsEqualTo(itemStack.ItemType),
                            clickAction: OnEntityClicked
                        ));
                    }

                    RishSetSelectedIndex(value);
                    SetSkillRequirements(skillRequirements);
                    SetToolRequirements(toolRequirements);
                    SetBuildingRequirement(buildingRequirement);
                    SetInputs(inputs);
                    SetOutputs(outputs);
                    SetHasVariedOutputs(hasVariedOutputs);
                }
            }

            private void OnEntityClicked(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct CraftContentProps
        {
            public EntityType entityType;
            public int entityId;
            public RishList<int> craftingRecipeIds;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct CraftContentState
        {
            public int selectedIndex;
            public Children skillRequirements;
            public Children toolRequirements;
            public Element buildingRequirement;
            public Children inputs;
            public Children outputs;
            public bool hasVariedOutputs;
        }
    }
}