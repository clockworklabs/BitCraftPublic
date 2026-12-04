using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.Onboarding.New
{
    public class OnAchievementPoints : OnboardingEvent
    {
        public override string Description => "Triggers when the player hits a certain achievement point threshold.";

        [SerializeField]
        private int points;

        public override void Activate()
        {
            base.Activate();
            Check(KnowledgeAchievementState.Get(Player.LocalEntityId));
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate += OnUpdate;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate -= OnUpdate;
        }
        
        private void OnUpdate(EventContext context, KnowledgeAchievementState oldrow, KnowledgeAchievementState newrow)
        {
            if (newrow.EntityId != Player.LocalEntityId)
            {
                return;
            }
            Check(newrow);
        }

        private void Check(KnowledgeAchievementState state)
        {
            if (state.GetTotalAchievementPoints() >= points)
            {
                TriggerEvent();
            }
        }
    }
}
