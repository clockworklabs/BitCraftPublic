using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Security.Policy;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class Prospecting : StaticDataScriptableObject<ProspectingDesc>
    {

        public enum ProspectingReward
        {
            Resource,
            Herd,
        }

        public string name = "Unknown";

        public string description;

        [LabelText("Reward"), HorizontalGroup("Reward"), StaticDataFilterable]
        public ProspectingReward rewardType;

        [HorizontalGroup("Reward"), HideLabel]
        [ShowIf(nameof(rewardType), ProspectingReward.Resource)]
        public ResourceClump resourceOutput;
        [ShowIf(nameof(rewardType), ProspectingReward.Resource)]
        public ResourceClump placeholderResource;
        [ShowIf(nameof(rewardType), ProspectingReward.Resource)]
        public bool isAquaticResource;

        public bool allowAquaticBreadCrumb;
        public bool allowAquaticProspecting;

        [HorizontalGroup("Reward"), HideLabel]
        [ShowIf(nameof(rewardType), ProspectingReward.Herd)]
        public EnemyAI herdOutput;

        [IconDropdown]
        public char icon;

        public string resourceUncoveredMessage = "Target Uncovered";
        public string breadcrumbFoundMessage = "You are getting nearer to your target";
        public string breadcrumbFoundBySomeoneElseMessage = "You are able to follow someone else's trail";
        public string resourceUncoveredBySomeoneElseMessage = "You are able to follow someone else's trail to the target";


        public float actionDuration;

        public List<Biome> biomeRequirements;

        public List<InputStack> equipmentRequirements;

        public List<InputStack> requiredItemsToStart;
        public List<InputStack> requiredItemsToInteractWithReward;
        public List<InputStack> consumedItemsByAbilityTrigger;

        public Vector2Int breadcrumbCount;
        public Vector2Int breadcrumbRadius;
        public Vector2Int distanceBetweenBreadcrumbs;
        public float deadzoneAngleBetweenCrumbs;
        public float pointerDuration;

        public int joinRadius;
        public int contributionPerVisitedBreadcrumb;
        public bool singleContributionOnly;
        public SkillAndExperienceGroup experiencePerNode;

        [InlineProperty, StaticDataFilterable, ListDrawerSettings(ListElementLabelName = "ToString")]
        public List<Stack> stepItemStacks;

        public float pctNodesForMaxContribution;

        public override string DisplayName
        {
            get
            {
                var biomeStr = biomeRequirements.FirstOrDefault()?.biomeName ?? "Undefined";
                return $"{name}_{biomeStr}";
            }
        }


        protected override ProspectingDesc ToSats()
        {
            return new ProspectingDesc
            {
                Id = id,
                Name = name,
                Description = description,
                ResourceClumpId = rewardType == ProspectingReward.Resource ? (resourceOutput?.id ?? 0) : 0,
                PlaceholderResourceClumpId = rewardType == ProspectingReward.Resource ? (placeholderResource?.id ?? 0) : 0,
                EnemyAiDescId = rewardType == ProspectingReward.Herd ? (herdOutput?.id ?? 0) : 0,
                IsAquaticResource = isAquaticResource,
                ProspectingDuration = actionDuration,
                BiomeRequirements = biomeRequirements.Select(b => (int)b.biomeType).ToList(),
                EquipmentRequirements = equipmentRequirements != null ? equipmentRequirements.Select(e => e.item.id).ToList() : new List<int>(),
                RequiredItemsToStart = requiredItemsToStart.Select(i => new ItemStack { ItemId = i.item?.id ?? i.cargo.id, ItemType = i.type, Quantity = i.quantity }).ToList(),
                RequiredItemsToInteractWithReward = requiredItemsToInteractWithReward.Select(i => new ItemStack { ItemId = i.item?.id ?? i.cargo.id, ItemType = i.type, Quantity = i.quantity }).ToList(),
                ConsumedItemsByAbilityTrigger = consumedItemsByAbilityTrigger.Select(i => new ItemStack { ItemId = i.item?.id ?? i.cargo.id, ItemType = i.type, Quantity = i.quantity }).ToList(),

                BreadCrumbCount = new List<int> { breadcrumbCount.x, breadcrumbCount.y },
                BreadCrumbRadius = new List<int> { breadcrumbRadius.x, breadcrumbRadius.y },
                DistanceBetweenBreadCrumbs = new List<int> { distanceBetweenBreadcrumbs.x, distanceBetweenBreadcrumbs.y },

                DeadzoneAngleBetweenCrumbs = deadzoneAngleBetweenCrumbs,
                PointerDuration = pointerDuration,
                JoinRadius = joinRadius,
                ContributionPerVisitedBreadCrumb = contributionPerVisitedBreadcrumb,
                IconAssetPath = icon.ToString(),
                ResourceUncoveredMessage = resourceUncoveredMessage,
                BreadcrumbFoundMessage = breadcrumbFoundMessage,
                BreadcrumbFoundBySomeoneElseMessage = breadcrumbFoundBySomeoneElseMessage,
                ResourceUncoveredBySomeoneElseMessage = resourceUncoveredBySomeoneElseMessage,
                AllowAquaticBreadCrumb = allowAquaticBreadCrumb,
                AllowAquaticProspecting = allowAquaticProspecting,
                ExperiencePerNode = experiencePerNode.ToSats(),
                PctNodesForMaxContribution = pctNodesForMaxContribution,
                SingleContributionOnly = singleContributionOnly,
                StepItemStacks = stepItemStacks?.Select(s => s.ToSats()).ToList() ?? new List<ItemStack>(),
            };
        }

        public override Action<List<ProspectingDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportProspectingDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_Prospecting__desc";
        }

        public override object GetPrimaryKey(ProspectingDesc sat)
        {
            return sat.Id;
        }

    }
}