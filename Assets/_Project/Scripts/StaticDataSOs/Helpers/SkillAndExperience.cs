using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public struct SkillAndExperience
    {
        [HorizontalGroup, SerializeField, LabelWidth(50)]
        public Skill skill;

        [HorizontalGroup(width: 150), SerializeField, LabelWidth(50), LabelText("Exp")]
        public float experience;

        public int SkillId => Valid ? skill.id : 0;
        public float Experience => experience;
        public Skill Skill => skill;
        public bool Valid => skill != null;

        public ExperienceStackF32 ToSats()
        {
            return new ExperienceStackF32
            {
                SkillId = SkillId,
                Quantity = experience
            };
        }

        public override string ToString()
        {
            return $"{(skill != null ? skill.DisplayName : "None")} {experience}";
        }
    }
}