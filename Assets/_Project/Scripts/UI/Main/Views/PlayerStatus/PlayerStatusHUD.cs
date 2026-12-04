using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class PlayerStatusHUD : RishElement<NoProps, PlayerStatusHUDState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            DialogueContext.OnShow += OnDialogueShow;
            DialogueContext.OnHide += OnDialogueHide;

            OnboardingFeatures.OnFeatureEnabled += OnFeatureEnabled;
            UIState.OnTogglableUIStateChanged += OnUITogglable;

            SpacetimeService.conn.Db.ThreatState.OnInsert += OnThreatInsert;
            SpacetimeService.conn.Db.ThreatState.OnDelete += OnThreatDelete;
        }

        void IMountingListener.ElementWillUnmount()
        {
            DialogueContext.OnShow -= OnDialogueShow;
            DialogueContext.OnHide -= OnDialogueHide;

            OnboardingFeatures.OnFeatureEnabled -= OnFeatureEnabled;
            UIState.OnTogglableUIStateChanged -= OnUITogglable;

            SpacetimeService.conn.Db.ThreatState.OnInsert -= OnThreatInsert;
            SpacetimeService.conn.Db.ThreatState.OnDelete -= OnThreatDelete;
        }

        protected override Element Render()
        {
            var actionBarVisible = (State.inCombat || State.actionBarVisible) && State.actionBarLearned;
            return MotionDiv.Create(
                initial: new Initial
                {
                    opacity = 0,
                    bottom = -171
                },
                animate: new Target
                {
                    opacity = State.hidden ? 0 : 1,
                    bottom = actionBarVisible ? 0 : -171
                },
                children: VStack.Create(
                    className: new ClassName
                    {
                        "player-status",
                        "text-white",
                        "text-drop-shadow"
                    },
                    gap: 2,
                    reversed: true,
                    children: new Children
                    {
                        ActionBar.Create(visible: actionBarVisible),
                        Div.Create(
                            children: new Children
                            {
                                VStack.Create(
                                    gap: 1,
                                    reversed: true,
                                    children: new Children
                                    {
                                        HStack.Create(
                                            className: "justify-content-between",
                                            gap: 5,
                                            children: new Children
                                            {
                                                HealthBar.Create(),
                                                StaminaBar.Create()
                                            }),
                                        HStack.Create(
                                            className: "justify-content-between",
                                            children: new Children
                                            {
                                                SatiationBar.Create(),
                                                TeleportBar.Create()
                                            }),
                                        HStack.Create(
                                            className: "justify-content-between",
                                            children: new Children
                                            {
                                                Buffs.Create(),
                                                Debuffs.Create()
                                            })
                                    }),
                                Portrait.Create()
                            })
                    }));
        }

        private void OnDialogueShow(DialogueSource source) => SetHidden(true);
        private void OnDialogueHide(DialogueSource source) => SetHidden(false);

        private void OnFeatureEnabled(OnboardingFeatures.Feature feature)
        {
            if (feature == OnboardingFeatures.Feature.ActionBar)
            {
                SetActionBarLearned(true);
            }
        }

        private void OnUITogglable() => SetActionBarVisible(UIState.IsOn(TogglableUI.ActionBar));

        private void OnThreatInsert(EventContext dbEvent, ThreatState insertedValue)
        {
            if (insertedValue.OwnerEntityId != Player.LocalEntityId) return;

            SetInCombat(true);
        }
        private void OnThreatDelete(EventContext dbEvent, ThreatState deletedValue)
        {
            if (deletedValue.OwnerEntityId != Player.LocalEntityId) return;

            SetInCombat(false);
        }
    }

    [RishValueType]
    public struct PlayerStatusHUDState
    {
        public bool hidden;
        public bool actionBarLearned;
        public bool actionBarVisible;
        public bool inCombat;

        [Default]
        private static PlayerStatusHUDState Default => new()
        {
            actionBarLearned = OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.ActionBar),
            actionBarVisible = true,
            inCombat = SpacetimeService.conn.Db.ThreatState.EntityId.Find(Player.LocalEntityId) != null,
        };
    }
}