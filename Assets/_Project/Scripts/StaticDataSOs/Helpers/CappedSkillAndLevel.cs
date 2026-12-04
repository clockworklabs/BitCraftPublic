using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public struct CappedSkillAndLevel
    {
        [HorizontalGroup, SerializeField, LabelWidth(50)]
        public Skill skill;

        [HorizontalGroup(width: 100), SerializeField, LabelWidth(50)]
        public int minLevel;

        [HorizontalGroup(width: 100), SerializeField, LabelWidth(50)]
        public int maxLevel;

        public int SkillId => Valid ? skill.id : 0;
        public Skill Skill => skill;
        public int MinLevel => minLevel;
        public int MaxLevel => maxLevel;
        public bool Valid => skill != null && MaxLevel >= MinLevel;

        public CappedLevelRequirement ToSats()
        {
            return new CappedLevelRequirement
            {
                SkillId = SkillId,
                MinLevel = minLevel,
                MaxLevel = maxLevel,

            };
        }

        public override string ToString()
        {
            return $"{(skill != null ? skill.DisplayName : "None")} {minLevel} - {maxLevel}";
        }
    }
}