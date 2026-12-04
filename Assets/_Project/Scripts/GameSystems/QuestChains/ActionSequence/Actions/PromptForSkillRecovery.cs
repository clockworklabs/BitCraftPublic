using BitCraft.UI.Randy;
using System;
using System.Linq;

namespace BitCraft.Onboarding.New
{
    public class PromptForSkillRecovery : AtomicAction
    {
        private Global.SubscriptionHandle subscription;

        public override string Description => "Display a choice for restoring skills to their previous value if available.";
        public override void Execute()
        {
            SubscribeToPreviousExperience();
        }

        private void SubscribeToPreviousExperience()
        {
            if (subscription != null && subscription.IsActive)
            {
                subscription.Unsubscribe();
            }

            // Note: OnSubscribed() won't be called if this subscription returns no row.
            subscription = SpacetimeService.global.SubscriptionBuilder().OnError(OnSubscriptionError).OnApplied(OnSubscribed).Subscribe(new[]
            {
                    $"SELECT * FROM previous_player_skills",
                });

        }

        private void OnSubscriptionError(Global.ErrorContext context, Exception exception)
        {
            Log.Info(exception);
            Done();
        }

        private void OnSubscribed(Global.SubscriptionEventContext context)
        {
            var previousName = context.Db.PreviousPlayerSkills.Iter().FirstOrDefault();
            if (previousName != null)
            {
                SkillRecoveryModal.OnDismissed += OnAnsweredPrompt;
                UIState.Open(ModalType.SkillRecoveryModal);
                UIState.AddStickyModal(ModalType.SkillRecoveryModal);
            }
            else
            {
                Done();
            }
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
        }

        private void OnAnsweredPrompt()
        {
            UIState.Close(ModalType.SkillRecoveryModal);
            Done();
        }

        public override void Cleanup()
        {
            if (subscription != null && subscription.IsActive)
            {
                subscription.Unsubscribe();
            }
        }
    }
}