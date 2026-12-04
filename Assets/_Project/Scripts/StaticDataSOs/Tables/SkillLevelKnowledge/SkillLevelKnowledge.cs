using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class SkillLevelKnowledge : StaticDataScriptableObject<SkillLevelKnowledgeDesc>
    {
        [Required, StaticDataFilterable]
        public Skill skill;

        [MinValue(1), StaticDataFilterable]
        public int level = 1;

        [Required, StaticDataFilterable]
        public SecondaryKnowledge knowledge;

        public override string DisplayName => $"{(skill != null ? skill.DisplayName : "=== Null Skill ===")} Level {level}";

        protected override SkillLevelKnowledgeDesc ToSats()
        {
            return new SkillLevelKnowledgeDesc
            {
                Id = id,
                SkillId = skill.id,
                Level = level,
                SecondaryKnowledgeId = knowledge.id,
            };
        }

        public override Action<List<SkillLevelKnowledgeDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportSkillLevelKnowledgeDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_skill_level_knowledge_desc";
        }

        public override object GetPrimaryKey(SkillLevelKnowledgeDesc sat)
        {
            return sat.Id;
        }
    }
}