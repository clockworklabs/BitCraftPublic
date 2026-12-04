using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public struct SkillAndLevel
    {
        [HorizontalGroup, SerializeField, LabelWidth(50)]
        public Skill skill;

        [HorizontalGroup(width: 100), SerializeField, LabelWidth(50)]
        public int level;

        public int SkillId => Valid ? skill.id : 0;
        public Skill Skill => skill;
        public int Level => level;
        public bool Valid => skill != null;

        public LevelRequirement ToSats()
        {
            return new LevelRequirement
            {
                SkillId = SkillId,
                Level = level
            };
        }

        public override string ToString()
        {
            return $"{(skill != null ? skill.DisplayName : "None")} {level}";
        }
    }
}