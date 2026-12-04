using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [Serializable, InlineProperty]
    public struct SkillAndExperienceGroup
    {
        [HorizontalGroup, SerializeField, LabelWidth(50)]
        public Skill skill;

        [HorizontalGroup(width: 500), SerializeField, LabelWidth(50), LabelText("Exp")]
        private PointGroupPicker picker;

        public int SkillId => skill != null ? skill.id : 0;
        public float Experience => PointGroup != null ? picker.Points : 0;
        public Skill Skill => skill;
        public PointGroup PointGroup => picker?.obj;
        public bool Valid => skill != null && picker != null && picker.obj != null;

        public SkillAndExperienceGroup(Skill skill, PointGroup pointGroup)
        {
            this.skill = skill;
            picker = new PointGroupPicker { obj = pointGroup };
        }

        public ExperienceStackF32 ToSats()
        {
            return new ExperienceStackF32
            {
                SkillId = Valid ? SkillId : 0,
                Quantity = Valid ? Experience : 0
            };
        }

        public override string ToString()
        {
            return $"{(skill != null ? skill.DisplayName : "None")} {Experience}";
        }
    }
}