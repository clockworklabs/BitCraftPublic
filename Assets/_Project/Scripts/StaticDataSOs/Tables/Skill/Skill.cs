using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Skill : StaticDataScriptableObject<SkillDesc>
    {
        [StaticDataFilterable]
        public SkillType skill;

        [StaticDataFilterable, RenameAssetField]
        public string skillName;

        public string title;

        [IconDropdown]
        public char icon;

        [TextArea]
        public string description;

        [StaticDataFilterable]
        public SkillCategory skillCategory;

        public int MaxLevel = 110;

        public override string DisplayName => skillName;

        protected override SkillDesc ToSats()
        {
            return new SkillDesc
            {
                Id = id,
                SkillType = (int)skill,
                Name = skillName,
                Description = description,
                IconAssetName = icon != default ? StaticDataHelper.CharToUnicode(icon) : "",
                Title = title,
                SkillCategory = skillCategory,
                MaxLevel = MaxLevel,
            };
        }

        public override Action<List<SkillDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportSkillDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_skill_desc";
        }

        public override object GetPrimaryKey(SkillDesc sat)
        {
            return sat.Id;
        }

        public string GetHyperlink()
        {
            if (skillCategory == SkillCategory.Profession)
            {
                return $"(prof={id})";
            }

            if (skillCategory == SkillCategory.Adventure)
            {
                return $"(skill={id})";
            }

            return "";
        }
    }
}