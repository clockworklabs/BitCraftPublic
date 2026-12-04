using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ExtractContent : RishElement<ExtractContentProps, ExtractContentState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                if (Props.extractionRecipeIds.Count > 0)
                {
                    SetSelectedIndex(0);
                }
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render()
            {
                if (Props.extractionRecipeIds.Count == 0)
                {
                    return Element.Null;
                }

                var options = new RishList<DropdownOption>();
                for (var i = 0; i < Props.extractionRecipeIds.Count; i++)
                {
                    var recipe = ExtractionRecipeDesc.Get(Props.extractionRecipeIds[i]);
                    var name = recipe.CargoId != 0
                        ? CargoDesc.Get(recipe.CargoId).Name
                        : ResourceDesc.Get(recipe.ResourceId).Name;
                    options.Add($"{i + 1}/{Props.extractionRecipeIds.Count} {name}");
                }

                return EntityDetailPanel.Create(
                    title: "Gather",
                    children: new Children
                    {
                        Props.extractionRecipeIds.Count > 1
                            ? Dropdown.Create(options: options, index: State.selectedIndex, action: SetSelectedIndex)
                            : Element.Null,
                        CreateRecipeSection("Requirements", new Children
                            {
                                State.skillRequirements.IsValid ? State.skillRequirements : Element.Null,
                                State.toolRequirements.IsValid ? State.toolRequirements : Element.Null,
                            }, stretchContent: true),
                        CreateRecipeSection("Inputs", new Children { State.input }),
                        State.materials.Count > 0
                            ? CreateRecipeSection("Materials required", new Children
                            {
                                Grid.Create(gap: 1, children: State.materials)
                            })
                            : Element.Null,
                        State.outputs.Count > 0 ? CreateRecipeArrow() : Element.Null,
                        State.outputs.Count > 0
                            ? CreateRecipeSection("Outputs", new Children
                            {
                                Grid.Create(
                                    gap: 1,
                                    children: State.outputs)
                            })
                            : Element.Null
                    });
            }

            private void SetSelectedIndex(int value)
            {
                var extractionRecipeDesc = ExtractionRecipeDesc.Get(Props.extractionRecipeIds[value]);

                using (ManagedContext.New())
                {
                    var skillRequirements = new Children();
                    foreach (var levelRequirement in extractionRecipeDesc.LevelRequirements)
                    {
                        skillRequirements.Add(SkillRequirement.Create(
                            id: levelRequirement.SkillId,
                            level: levelRequirement.Level));
                    }

                    var toolRequirements = new Children();
                    foreach (var toolRequirement in extractionRecipeDesc.ToolRequirements)
                    {
                        toolRequirements.Add(ToolRequirement.Create(
                            id: toolRequirement.ToolType,
                            tier: toolRequirement.Level));
                    }

                    var isCargo = extractionRecipeDesc.CargoId != 0;
                    var entityId = isCargo ? extractionRecipeDesc.CargoId : extractionRecipeDesc.ResourceId;

                    var input = EntityConcept.Create(
                        type: isCargo ? EntityType.Cargo : EntityType.Resource,
                        id: entityId,
                        clickAction: OnEntityClicked);

                    var outputs = new Children();
                    var materials = new Children();
                    foreach (var stack in extractionRecipeDesc.ConsumedItemStacks)
                    {
                        materials.Add(EntityInstance.Create(
                            type: stack.ItemType == ItemType.Item ? EntityType.Item : EntityType.Cargo,
                            id: stack.ItemId,
                            quantity: stack.Quantity,
                            selectable: true,
                            clickAction: OnEntityClicked));
                    }
                    foreach (var probabilisticItemStack in extractionRecipeDesc.ExtractedItemStacks)
                    {
                        var itemStack = probabilisticItemStack.ItemStack;
                        if (itemStack == null)
                        {
                            continue;
                        }

                        outputs.Add(EntityConcept.Create(
                            type: itemStack.ItemType == ItemType.Cargo ? EntityType.Cargo : EntityType.Item,
                            id: itemStack.ItemId,
                            showItemList: true,
                            clickAction: OnEntityClicked
                        ));
                    }

                    if (extractionRecipeDesc.ResourceId != 0 && extractionRecipeDesc.SpawnedPlaceables != null)
                    {
                        foreach (var spawn in extractionRecipeDesc.SpawnedPlaceables)
                        {
                            if (spawn.PlaceableId <= 0 || spawn.Chance <= 0) continue;
                            outputs.Add(EntityConcept.Create(
                                type: EntityType.Placeable,
                                id: spawn.PlaceableId,
                                clickAction: OnEntityClicked));
                        }
                    }

                    RishSetSelectedIndex(value);
                    SetSkillRequirements(skillRequirements);
                    SetToolRequirements(toolRequirements);
                    SetInput(input);
                    SetOutputs(outputs);
                    SetMaterials(materials);
                }
            }

            private void OnEntityClicked(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct ExtractContentProps
        {
            public EntityType entityType;
            public int entityId;
            public RishList<int> extractionRecipeIds;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ExtractContentState
        {
            public int selectedIndex;
            public Children skillRequirements;
            public Children toolRequirements;
            public Element input;
            public Children outputs;
            public Children materials;
        }

    }
}