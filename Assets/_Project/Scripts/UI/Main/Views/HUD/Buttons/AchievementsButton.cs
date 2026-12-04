using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class AchievementsButton : RishElement<NoProps, AchievementsButtonState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate += KnowledgeItemState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate += KnowledgeCargoState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate += KnowledgeResourceState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate += KnowledgeCraftState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate += KnowledgeAchievementState_OnUpdate;

                if (KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievementState))
                {
                    SetupState(knowledgeAchievementState);
                }
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeItemState.OnUpdate -= KnowledgeItemState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeCargoState.OnUpdate -= KnowledgeCargoState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= KnowledgeResourceState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= KnowledgeCraftState_OnUpdate;
                SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate -= KnowledgeAchievementState_OnUpdate;
            }

            protected override Element Render() => ModalHUDButton.Create(
                modal: ModalType.Achievements,
                pipCounter: State.claimableAchievementsCount,
                requiredOnboardingFeature: OnboardingFeatures.Feature.CompendiumWindow,
                showDivider: true);

            private void SetupState(KnowledgeAchievementState knowledgeAchievementState)
            {
                var claimableAchievementsCount = 0;

                foreach (var knowledgeEntry in knowledgeAchievementState.Entries)
                {
                    if (knowledgeEntry.State == KnowledgeState.Discovered &&
                        AchievementDesc.TryGet(knowledgeEntry.Id, out var achievementDesc) &&
                        achievementDesc.GetCompletion() >= 1f)
                    {
                        claimableAchievementsCount++;
                    }
                }

                SetClaimableAchievementsCount(claimableAchievementsCount);
            }

            private void ExperienceState_OnUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId && KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievementState))
                {
                    SetupState(knowledgeAchievementState);
                }
            }

            private void KnowledgeItemState_OnUpdate(EventContext dbEvent, KnowledgeItemState oldValue, KnowledgeItemState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId && KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievementState))
                {
                    SetupState(knowledgeAchievementState);
                }
            }

            private void KnowledgeCargoState_OnUpdate(EventContext dbEvent, KnowledgeCargoState oldValue, KnowledgeCargoState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId && KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievementState))
                {
                    SetupState(knowledgeAchievementState);
                }
            }

            private void KnowledgeResourceState_OnUpdate(EventContext dbEvent, KnowledgeResourceState oldValue, KnowledgeResourceState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId && KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievementState))
                {
                    SetupState(knowledgeAchievementState);
                }
            }

            private void KnowledgeCraftState_OnUpdate(EventContext dbEvent, KnowledgeCraftState oldValue, KnowledgeCraftState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId && KnowledgeAchievementState.TryGet(Player.LocalEntityId, out var knowledgeAchievementState))
                {
                    SetupState(knowledgeAchievementState);
                }
            }

            private void KnowledgeAchievementState_OnUpdate(EventContext dbEvent, KnowledgeAchievementState oldValue, KnowledgeAchievementState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    SetupState(newValue);
                }
            }
        }

        [RishValueType]
        public struct AchievementsButtonState
        {
            public int claimableAchievementsCount;
        }
    }
}