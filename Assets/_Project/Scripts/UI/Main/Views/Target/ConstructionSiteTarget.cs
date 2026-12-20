using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class ConstructionSiteTarget : RishElement<ConstructionSiteTargetProps, ConstructionSiteTargetState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate += OnProjectSiteUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate -= OnProjectSiteUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                InitialSetup(ProjectSiteState.Get(Props.entityId));
                SetupToolbelt(InventoryState.GetByOwner(Player.LocalEntityId, 1));
                SetupExperience(ExperienceState.Get(Player.LocalEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                PropertyProps secondaryInfo1;
                if (State.requiredToolType > 0)
                {
                    var sufficed = State.playerToolTier >= State.requiredToolTypeTier;

                    secondaryInfo1 = new PropertyProps
                    {
                        text = $"{{0}} {{1}}|~{State.requiredToolTypeName}|~{TierFormat.LongName(State.requiredToolTypeTier)}",
                        icon = sufficed ? BasicIcons.Check : BasicIcons.Cross,
                        iconColor = sufficed ? Property.IconColor.Positive : Property.IconColor.Negative
                    };
                }
                else
                {
                    secondaryInfo1 = default;
                }

                PropertyProps secondaryInfo2;
                if (State.requiredSkillId > 0)
                {
                    var sufficed = State.playerSkillLevel >= State.requiredSkillLevel;

                    secondaryInfo2 = new PropertyProps
                    {
                        text = $"Lv. {{0}} {{1}}|~{State.requiredSkillLevel}|~{State.requiredSkillName}",
                        icon = sufficed ? BasicIcons.Check : BasicIcons.Cross,
                        iconColor = sufficed ? Property.IconColor.Positive : Property.IconColor.Negative
                    };
                }
                else
                {
                    secondaryInfo2 = default;
                }

                return AbstractTarget.Create(
                    entityId: Props.entityId,
                    portrait: ConceptPortrait.Create(conceptFrame: State.isResource ? ResourceConcept.Create(id: State.descriptionId) : BuildingConcept.Create(id: State.descriptionId)),
                    name: State.name,
                    progressBar: EffortProgressBar.Create(value: State.progress, total: State.total),
                    primaryInfo: State.tier > 0 ? TierFormat.LongName(State.tier) : null,
                    secondaryInfo1: secondaryInfo1,
                    secondaryInfo2: secondaryInfo2);
            }

            private void OnProjectSiteUpdate(EventContext ctx, ProjectSiteState oldValue, ProjectSiteState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId || newValue.InventoryIndex != 1) return;

                SetupToolbelt(newValue);
            }

            private void OnExperienceUpdate(EventContext ctx, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetupExperience(newValue);
            }

            private void InitialSetup(ProjectSiteState state)
            {
                LevelRequirement levelRequirement;
                ToolRequirement toolRequirement;
                int id, total;
                bool isResource;
                string name;
                Tier tier;
                if (ConstructionRecipeDesc.TryGet(state.ConstructionRecipeId, out var constructionRecipe))
                {
                    id = constructionRecipe.BuildingDescriptionId;
                    total = constructionRecipe.ActionsRequired;
                    isResource = false;

                    levelRequirement = constructionRecipe.LevelRequirements.Count > 0
                        ? constructionRecipe.LevelRequirements[0]
                        : null;

                    toolRequirement = constructionRecipe.ToolRequirements.Count > 0
                        ? constructionRecipe.ToolRequirements[0]
                        : null;

                    if (BuildingDesc.TryGet(id, out var description))
                    {
                        name = description.Name;
                        tier = description.Level;
                    }
                    else
                    {
                        name = null;
                        tier = default;
                    }
                }
                else if (ResourcePlacementRecipeDesc.TryGet(state.ResourcePlacementRecipeId, out var resourcePlacementRecipeDesc))
                {
                    id = resourcePlacementRecipeDesc.ResourceDescriptionId;
                    total = resourcePlacementRecipeDesc.ActionsRequired;
                    isResource = true;

                    levelRequirement = resourcePlacementRecipeDesc.LevelRequirements.Count > 0
                        ? resourcePlacementRecipeDesc.LevelRequirements[0]
                        : null;

                    toolRequirement = resourcePlacementRecipeDesc.ToolRequirements.Count > 0
                        ? resourcePlacementRecipeDesc.ToolRequirements[0]
                        : null;

                    if (ResourceDesc.TryGet(id, out var description))
                    {
                        name = description.Name;
                        tier = description.Tier;
                    }
                    else
                    {
                        name = null;
                        tier = default;
                    }
                }
                else
                {
                    id = 0;
                    total = 0;
                    isResource = false;
                    levelRequirement = null;
                    toolRequirement = null;
                    name = null;
                    tier = default;
                }

                SetDescriptionId(id);
                SetProgress(state.Progress);
                SetName(name);
                SetTier(tier);
                SetTotal(total);
                SetIsResource(isResource);
                SetRequiredSkillId(levelRequirement?.SkillId ?? 0);
                SetRequiredSkillName(SkillDesc.Get(levelRequirement?.SkillId ?? 0)?.Name);
                SetRequiredSkillLevel(levelRequirement?.Level ?? 0);
                SetRequiredToolType(toolRequirement?.ToolType ?? 0);
                SetRequiredToolTypeName(ToolTypeDesc.Get(toolRequirement?.ToolType ?? 0)?.Name);
                SetRequiredToolTypeTier(toolRequirement?.Level ?? 0);

                Setup(state);
            }

            private void Setup(ProjectSiteState state) => SetProgress(state.Progress);

            private void SetupToolbelt(InventoryState state)
            {
                var toolTier = 0;
                foreach (var pocket in state.Pockets)
                {
                    var stack = pocket.Contents;
                    if (stack == null || stack.Quantity <= 0 || stack.ItemId <= 0 || stack.ItemType != ItemType.Item || !ToolDesc.TryGet(stack.ItemId, out var tool) || tool.ToolType != State.requiredToolType) continue;
                    toolTier = tool.Level;
                    break;
                }

                SetPlayerToolTier(toolTier);
            }

            private void SetupExperience(ExperienceState state) => SetPlayerSkillLevel(state?.ExperienceStacks.FirstOrDefault(s => s.SkillId == State.requiredSkillId)?.Level ?? 0);
        }

        [RishValueType]
        public struct ConstructionSiteTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct ConstructionSiteTargetState
        {
            public int descriptionId;

            public RishString name;
            public Tier tier;
            public int total;
            public bool isResource;
            public int requiredSkillId;
            public int requiredSkillLevel;
            public RishString requiredSkillName;
            public int requiredToolType;
            public int requiredToolTypeTier;
            public RishString requiredToolTypeName;

            public int progress;
            public int playerToolTier;
            public int playerSkillLevel;
        }
    }
}