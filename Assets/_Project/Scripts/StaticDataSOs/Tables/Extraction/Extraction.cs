using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public partial class Extraction : StaticDataScriptableObject<ExtractionRecipeDesc>
    {
        [StaticDataFilterable, InlineProperty]
        public Target target;

        public List<SecondaryKnowledge> discoveryTriggers;

        public List<SecondaryKnowledge> requiredKnowledges;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel"), StaticDataFilterable]
        public List<StackAndChance> extractedStacks;

        public float timeRequirement;

        [InlineButton("DetermineStamina", ShowIf = "@this.staminaRequirement.pointGroup == null")]
        public PointGroupPicker staminaRequirement;

        public int toolDurabilityLost;

        [HorizontalGroup("AutoCalc"), DisplayAsString, ShowInInspector]
        public float ResourceHealth => target.resource != null ? target.resource.maxHealth : 1;

        [HorizontalGroup("AutoCalc"), DisplayAsString, ShowInInspector]
        public float TotalExp => experiencePerProgress is not null
            ? experiencePerProgress.GetExperience() * ResourceHealth
            : 0;

        public List<InputStack> consumedStacks;

        [StaticDataFilterable]
        public List<ToolAndTier> toolRequirements;

        [StaticDataFilterable]
        public List<SkillAndLevel> levelRequirements;

        [StaticDataFilterable]
        public List<SecondaryKnowledge> blockingKnowledges;

        public List<EmpirePermission> empirePermissionsRequired;

        public ExpPerProgress experiencePerProgress;

        public int range;

        public bool allowUseHands;

        public string verbPhrase;

        [StaticDataFilterable]
        public RecipePerformancePicker recipePerformance;

        [StaticDataFilterable]
        public bool showInProgression;

        [ListDrawerSettings(ListElementLabelName = "GetListLabel")]
        public List<SpawnedPlaceableEntry> spawnedPlaceables;

        public List<PlaceableSelfBuffChance> selfBuffs;

        [Tooltip("Every listed buff must be active. Leave empty for no buff requirement. Consumed buffs are removed only on a successful extraction.")]
        public List<BuffRequirement> requiredBuffs;

        [Serializable]
        public struct BuffRequirement
        {
            [Required]
            public Buff buff;
            public bool consume;
        }

        public override string DisplayName => target.ToString();

        protected override ExtractionRecipeDesc ToSats()
        {
            return new ExtractionRecipeDesc
            {
                Id = id,
                ResourceId = target.type == Target.Type.Resource ? target.resource.id : 0,
                CargoId = target.type == Target.Type.Cargo ? target.cargo.id : 0,
                DiscoveryTriggers = discoveryTriggers?.Select(s => s.id).ToList() ?? new List<int>(),
                RequiredKnowledges = requiredKnowledges?.Select(s => s.id).ToList() ?? new List<int>(),
                TimeRequirement = timeRequirement,
                StaminaRequirement = staminaRequirement.Points,
                ToolDurabilityLost = toolDurabilityLost,
                ExtractedItemStacks = extractedStacks?.Select(s => s.ToSats()).ToList() ?? new List<ProbabilisticItemStack>(),
                ConsumedItemStacks = consumedStacks?.Select(s => s.ToSats()).ToList() ?? new List<InputItemStack>(),
                Range = range,
                ToolRequirements = toolRequirements?.Select(t => t.ToSats()).ToList() ?? new List<ToolRequirement>(),
                AllowUseHands = allowUseHands,
                LevelRequirements = levelRequirements?.Select(l => l.ToSats()).ToList() ?? new List<LevelRequirement>(),
                BlockingKnowledges = blockingKnowledges != null ? blockingKnowledges.Select(s => s.id).ToList() : new List<int>(),
                ExperiencePerProgress = experiencePerProgress.ToSats(this),
                VerbPhrase = verbPhrase,
                ToolMeshIndex = StaticDataHelper.GetToolMeshIndexWithDefault(toolRequirements, recipePerformance.obj),
                RecipePerformanceId = recipePerformance.GetId(),
                EmpireRankRequirement = null, // [FINAL RELEASE] Obsolete, replaced by EmpirePermissionRequired
                ShowInProgression = showInProgression,
                EmpirePermissionRequired = empirePermissionsRequired.Count == 0 ? null : empirePermissionsRequired[0],
                SpawnedPlaceables = spawnedPlaceables?.Select(entry => entry.ToSats()).ToList() ?? new List<ExtractionSpawnedPlaceable>(),
                SelfBuffs = selfBuffs?.Select(x => x.ToSats()).ToList() ?? new List<BitCraft.Spacetime.PlaceableSelfBuffChance>(),
                RequiredBuffs = requiredBuffs?.Where(requirement => requirement.buff != null)
                    .Select(requirement => new ExtractionBuffRequirement { BuffId = requirement.buff.id, Consume = requirement.consume }).ToList(),
            };
        }

        public override Action<List<ExtractionRecipeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportExtractionRecipeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_extraction_recipe_desc";
        }

#if UNITY_EDITOR
        private void DetermineStamina()
        {
            var tier = new ExpPerProgress().CalculateTier(this);
            var pointGroupName = tier > 0 ? $"T{tier}_StaminaDrain" : "_Zero";
            var pointGroup = StaticDataHelper.LoadGlobals<PointGroup>().FirstOrDefault(p => p.name == pointGroupName);
            if (pointGroup == null)
            {
                return;
            }

            staminaRequirement = new PointGroupPicker { obj = pointGroup };
        }
#endif

        public override object GetPrimaryKey(ExtractionRecipeDesc sat)
        {
            return sat.Id;
        }

        [Serializable, InlineProperty]
        public struct SpawnedPlaceableEntry
        {
            [Required]
            public Placeable placeable;

            [LabelText("Spawn chance"), InfoBox("Each chance is multiplied by the damage done during the extraction. A value of 0.1 would result in 100% spawn chance when dealing 10 damage.")]
            public float chance;

            [LabelText("Spawn radius"), MinMaxSlider(0, 10)]
            public Vector2Int spawnRadius;

            public ExtractionSpawnedPlaceable ToSats()
            {
                return new ExtractionSpawnedPlaceable
                {
                    PlaceableId = placeable != null ? placeable.id : 0,
                    Chance = chance,
                    RadiusMin = spawnRadius.x,
                    RadiusMax = spawnRadius.y,
                };
            }

            public string GetListLabel()
            {
                return placeable != null ? placeable.DisplayName : "=== Null Placeable ===";
            }
        }
    }
}
