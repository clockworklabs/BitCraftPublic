using System.Collections;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Cinemachine;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnSkillLevelReached : OnboardingEvent
    {
        [SerializeField]
        private int level;

        [SerializeField, HideLabel, HorizontalGroup, ToggleButtons("Any Skill", "Specific Skill", true)]
        private bool anySkill = true;
        
        [SerializeField, HideLabel, HorizontalGroup, HideIf(nameof(anySkill))]
        private Skill skill;

        public override string Description =>
            "Triggers when the player hits a certain level in a certain skill, or any skill.";

        public override void Activate()
        {
            base.Activate();
            SpacetimeService.conn.Db.ExperienceState.OnUpdate +=  ExperienceTable_OnUpdate;
            CheckSkills(Player.Local.Experience);
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceTable_OnUpdate;
        }

        private void ExperienceTable_OnUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            CheckSkills(newValue);
        }

        private void CheckSkills(ExperienceState exp)
        {
            bool passed = false;
            if (anySkill)
            {
                passed = exp.ExperienceStacks.Any((a) => a.Level >= level);
            }
            else
            {
                var xpStack = exp.ExperienceStacks.FirstOrDefault(e => e.SkillId == skill.id);
                if (xpStack != null)
                {
                    passed = xpStack.Level >= level;
                }
            }

            if (passed)
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceTable_OnUpdate;
                TriggerEvent();
            }
        }
    }
}
