using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using System.Collections.Generic;

namespace BitCraft.UI.Randy
{
    public partial class ConstructionModal : RishElement<ConstructionModalProps>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnDelete += OnDelete;

            PopupEvents.RaiseOpenEvent(PopupType.ProjectSite);
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ProjectSiteState.OnDelete -= OnDelete;

            PopupEvents.RaiseCloseEvent(PopupType.ProjectSite);
        }

        void IPropsListener.PropsDidChange()
        {
            UIState.OpenDependency(ModalType.Inventory, Props.entityId);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!ProjectSiteState.TryGet(Props.entityId, out var projectSite))
            {
                return Element.Null;
            }

            string iconAddress;
            string name;
            int tier;
            string description;
            int actionsRequired;
            ToolRequirement toolRequirement = null;
            LevelRequirement levelRequirement = null;
            List<InputItemStack> consumedItemStacks = null;
            List<InputItemStack> consumedCargoStacks = null;

            if (ConstructionRecipeDesc.TryGet(projectSite.ConstructionRecipeId, out var recipe) && BuildingDesc.TryGet(recipe.BuildingKey, out var building))
            {
                iconAddress = building.IconAssetName;
                name = building.Name;
                tier = building.Level;
                description = building.Description;
                toolRequirement = recipe.ToolRequirements.FirstOrDefault();
                consumedItemStacks = recipe.ConsumedItemStacks;
                consumedCargoStacks = recipe.ConsumedCargoStacks;
                actionsRequired = recipe.ActionsRequired;
                levelRequirement = recipe.LevelRequirements.FirstOrDefault();
            }
            else if (ResourcePlacementRecipeDesc.TryGet(projectSite.ResourcePlacementRecipeId, out var plantingRecipe) && ResourceDesc.TryGet(plantingRecipe.ResourceKey, out var resource))
            {
                iconAddress = resource.IconAssetName;
                name = resource.Name;
                tier = resource.Tier;
                description = resource.Description;
                toolRequirement = plantingRecipe.ToolRequirements.FirstOrDefault();
                consumedItemStacks = plantingRecipe.ConsumedItemStacks;
                consumedCargoStacks = plantingRecipe.ConsumedCargoStacks;
                actionsRequired = plantingRecipe.ActionsRequired;
                levelRequirement = plantingRecipe.LevelRequirements.FirstOrDefault();
            }
            else
            {
                return Element.Null;
            }

            var toolType = toolRequirement?.ToolType ?? 0;
            var toolTier = toolRequirement?.Level ?? 0;
            var skillId = levelRequirement?.SkillId ?? 0;
            var skillLevel = levelRequirement?.Level ?? 0;


            var items = new RishList<Material>();
            if (consumedItemStacks != null)
            {
                foreach (var stack in consumedItemStacks)
                {
                    if (stack.ItemId <= 0 || stack.Quantity <= 0)
                    {
                        continue;
                    }

                    items.Add(new Material
                    {
                        id = stack.ItemId,
                        quantity = stack.Quantity
                    });
                }
            }

            var cargos = new RishList<Material>();
            if (consumedCargoStacks != null)
            {
                foreach (var stack in consumedCargoStacks)
                {
                    if (stack.ItemId <= 0 || stack.Quantity <= 0)
                    {
                        continue;
                    }

                    cargos.Add(new Material
                    {
                        id = stack.ItemId,
                        quantity = stack.Quantity
                    });
                }
            }

            return InteriorModal.Create(
                entityId: Props.entityId,
                size: Modal.Size.MD,
                title: "Project Site",
                content: Content.Create(
                    entityId: Props.entityId,
                    iconAddress: iconAddress,
                    name: name,
                    tier: tier,
                    description: description,
                    requirements: new Requirements
                    {
                        actionsRequired = actionsRequired,
                        items = items,
                        cargos = cargos,
                        toolType = toolType,
                        toolTier = toolTier,
                        skillId = skillId,
                        skillLevel = skillLevel,
                    }));
        }

        private void OnDelete(EventContext dbEvent, ProjectSiteState deletedValue)
        {
            if (deletedValue.EntityId == Props.entityId)
            {
                UIState.CloseInterior(deletedValue.EntityId);
            }
        }
    }

    [RishValueType]
    public struct ConstructionModalProps
    {
        public ulong entityId;
    }
}