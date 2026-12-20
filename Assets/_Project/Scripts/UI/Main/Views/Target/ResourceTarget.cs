using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class ResourceTarget : RishElement<ResourceTargetProps, ResourceTargetState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ResourceHealthState.OnUpdate += OnResourceHealthUpdate;
                SpacetimeService.conn.Db.ResourceHealthState.OnDelete += OnResourceHealthDelete;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ResourceHealthState.OnUpdate -= OnResourceHealthUpdate;
                SpacetimeService.conn.Db.ResourceHealthState.OnDelete -= OnResourceHealthDelete;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupStaticData(ResourceState.Get(Props.entityId));
                SetupHealth(ResourceHealthState.Get(Props.entityId));
                SetupToolbelt(InventoryState.GetByOwner(Player.LocalEntityId, 1));
                SetupExperience(ExperienceState.Get(Player.LocalEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!State.health.HasValue) return Element.Null;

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
                    portrait: ConceptPortrait.Create(conceptFrame: ResourceConcept.Create(id: State.descriptionId)),
                    name: State.name,
                    progressBar: HealthProgressBar.Create(value: State.health.Value, total: State.maxHealth, hideLabel: State.ignoreDamage),
                    primaryInfo: State.tier > 0 ? $"{{0}} - {{1}}|~{TierFormat.LongName(State.tier)}|~{State.tag}" : State.tag,
                    secondaryInfo1: secondaryInfo1,
                    secondaryInfo2: secondaryInfo2);
            }

            private void OnResourceHealthUpdate(EventContext ctx, ResourceHealthState oldValue, ResourceHealthState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupHealth(newValue);
            }
            private void OnResourceHealthDelete(EventContext ctx, ResourceHealthState deletedValue)
            {
                if (deletedValue.EntityId != Props.entityId) return;

                SetupHealth(null);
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

            private void SetupStaticData(ResourceState state)
            {
                var id = state.ResourceId;
                SetDescriptionId(id);

                string name, tag;
                Tier tier;
                int maxHealth;
                bool ignoreDamage;
                if (ResourceDesc.TryGet(id, out var description))
                {
                    name = description.Name;
                    tag = description.Tag;
                    tier = description.Tier;
                    maxHealth = description.MaxHealth;
                    ignoreDamage = description.IgnoreDamage;
                }
                else
                {
                    name = null;
                    tag = null;
                    tier = default;
                    maxHealth = 0;
                    ignoreDamage = false;
                }

                LevelRequirement levelRequirement;
                ToolRequirement toolRequirement;
                if (ExtractionRecipeDesc.TryGetFromResource(id, out var extractionRecipe))
                {
                    levelRequirement = extractionRecipe.LevelRequirements.Count > 0
                        ? extractionRecipe.LevelRequirements[0]
                        : null;

                    toolRequirement = extractionRecipe.ToolRequirements.Count > 0
                        ? extractionRecipe.ToolRequirements[0]
                        : null;
                }
                else
                {
                    levelRequirement = null;
                    toolRequirement = null;
                }

                SetName(name);
                SetTag(tag);
                SetTier(tier);
                SetMaxHealth(maxHealth);
                SetIgnoreDamage(ignoreDamage);
                SetRequiredSkillId(levelRequirement?.SkillId ?? 0);
                SetRequiredSkillName(SkillDesc.Get(levelRequirement?.SkillId ?? 0)?.Name);
                SetRequiredSkillLevel(levelRequirement?.Level ?? 0);
                SetRequiredToolType(toolRequirement?.ToolType ?? 0);
                SetRequiredToolTypeName(ToolTypeDesc.Get(toolRequirement?.ToolType ?? 0)?.Name);
                SetRequiredToolTypeTier(toolRequirement?.Level ?? 0);
            }

            private void SetupHealth(ResourceHealthState state) => SetHealth(state != null ? Mathf.CeilToInt(state.Health) : null);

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
        public struct ResourceTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct ResourceTargetState
        {
            public int descriptionId;

            public RishString name;
            public Tier tier;
            public RishString tag;
            public int maxHealth;
            public bool ignoreDamage;
            public int requiredSkillId;
            public int requiredSkillLevel;
            public RishString requiredSkillName;
            public int requiredToolType;
            public int requiredToolTypeTier;
            public RishString requiredToolTypeName;

            public int? health;
            public int playerToolTier;
            public int playerSkillLevel;
        }
    }
}