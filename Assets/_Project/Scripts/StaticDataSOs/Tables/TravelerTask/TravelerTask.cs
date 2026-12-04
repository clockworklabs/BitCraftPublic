using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class TravelerTask : StaticDataScriptableObject<TravelerTaskDesc>, ICustomTableUploader<TravelerTask, TravelerTaskDesc>
    {
        [ListDrawerSettings(ListElementLabelName = "ToString"), Required]
        public CappedSkillAndLevel levelRequirement;

        [ListDrawerSettings(ListElementLabelName = "ToString"), Required]
        public List<Stack> requiredItems;

        public List<SecondaryKnowledge> requiredKnowledges;

        public List<SecondaryKnowledge> blockingKnowledges;

        [ListDrawerSettings(ListElementLabelName = "ToString"), Required]
        public List<Stack> rewardedItems;

        [StaticDataFilterable]
        public SkillAndExperienceGroup rewardedExperience;

        public string description;

        public override string DisplayName => GetDisplayName();

        protected override TravelerTaskDesc ToSats()
        {
            return new TravelerTaskDesc
            {
                Id = id,
                RequiredItems = requiredItems.Select(s => s.ToSats()).ToList() ?? new List<ItemStack>(),
                RewardedItems = rewardedItems.Select(s => s.ToSats()).ToList() ?? new List<ItemStack>(),
                LevelRequirement = levelRequirement.ToSats(),
                RewardedExperience = rewardedExperience.ToSats(),
                Description = description ?? "",
            };
        }

        public bool UploadTable(List<TravelerTask> allEntries)
        {
            var uploadTravelerTaskRecords = allEntries.Select(entry => entry.ToSats()).ToList();
            SpacetimeService.conn.Reducers.ImportTravelerTaskDesc(uploadTravelerTaskRecords);

            var uploadTravelerTaskKnowledgeRequirementRecords = allEntries.Select(entry => entry.ToKnowledgeRequirementSats()).ToList();
            SpacetimeService.conn.Reducers.ImportTravelerTaskKnowledgeRequirementDesc(uploadTravelerTaskKnowledgeRequirementRecords);
            return true;
        }

        public TravelerTaskKnowledgeRequirementDesc ToKnowledgeRequirementSats()
        {
            return new TravelerTaskKnowledgeRequirementDesc
            {
                TravelerTaskId = id,
                RequiredKnowledges = ToKnowledgeIds(requiredKnowledges),
                BlockingKnowledges = ToKnowledgeIds(blockingKnowledges),
            };
        }

        private List<int> ToKnowledgeIds(List<SecondaryKnowledge> knowledges)
        {
            if (knowledges == null)
            {
                return new List<int>();
            }
            return knowledges.Select(knowledge => knowledge.id).ToList();
        }

        public override Action<List<TravelerTaskDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportTravelerTaskDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_traveler_task_desc";
        }

        private string GetDisplayName()
        {
            return $"{levelRequirement.Skill.name}_L{levelRequirement.MinLevel}_{levelRequirement.MaxLevel}_{requiredItems[0].item.name}_x{requiredItems[0].quantity}";
        }

        public override object GetPrimaryKey(TravelerTaskDesc sat)
        {
            return sat.Id;
        }

    }
}
