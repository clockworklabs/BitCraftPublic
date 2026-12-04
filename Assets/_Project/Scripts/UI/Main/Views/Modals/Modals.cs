using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Modals : RishElement<NoProps, ModalsState>, IMountingListener
    {
        private WindowsContext Context { get; set; }

        void IMountingListener.ElementDidMount()
        {
            Context = GetFirstAncestorOfType<WindowsContext>();
            UIState.OnWindowRefocus += MoveToFront;
        }

        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnWindowRefocus -= MoveToFront;
        }

        protected override Element Render() => Div.Create(
            className: "absolute-fill",
            children: new Children
            {
                Interiors.Create(),
                VaultModalWrapper.Create(key: 1, type: ModalType.Vault),
                InventoryModal.Create(),
                CompendiumModalWrapper.Create(key: 2, type: ModalType.Compendium),
                PlayerVoteWindowWrapper.Create(key: 4, type: ModalType.PlayerVote),
                UserModerationModalWrapper.Create(key: 5, type: ModalType.UserModeration),
                AchievementsModalWrapper.Create(key: 6, type: ModalType.Achievements),
                OptionsModal.Create(),
                OnboardingHintModal.Create(),
                OnboardingControlSchemeModal.Create(),
                OnboardingStuckDetectionModal.Create(),
                QuestItemHandInConfirmationModal.Create(),
                CharacterModal.Create(entityId: Player.LocalEntityId),
                ClaimUniqueModal.Create(key: 7),
                ArbitraryClaimUniqueModalWrapper.Create(key: 7, type: ModalType.ArbitraryClaim),
                EmpireModal.Create(),
                ArbitraryEmpireModal.Create(),
                TradeFinderModalWrapper.Create(key: 9, type: ModalType.TradeFinder),
                Alerts.Create(),
                EmblemEditorModalWrapper.Create(key: 10, type: ModalType.EmblemEditor),
                TravelerTasksModalWrapper.Create(key: 11, type: ModalType.TravelerTasks),
                SocialModal.Create(),
                AbilitiesModal.Create(),
                NewsModal.Create(),
                QuestLogModalWrapper.Create(key: 12, ModalType.QuestLog),
                LabelInspectionModal.Create(),
                PlayerUsernameModal.Create(), // TODO: This shouldn't be a UniqueModal. It doesn't have a hotkey and can't be opened on demand. We should do something different for onboarding windows.
                SkillRecoveryModal.Create(), // TODO: This shouldn't be a UniqueModal. It doesn't have a hotkey and can't be opened on demand. We should do something different for onboarding windows.
            });

        private void MoveToFront(ulong guid) => Context.MoveToFront(guid);

        public class VaultModalWrapper : ModalPropsWrapper<VaultModal, VaultModalProps> { }
        public class CompendiumModalWrapper : ModalPropsWrapper<CompendiumModal, CompendiumModalProps> { }
        public class PlayerVoteWindowWrapper : ModalPropsWrapper<PlayerVoteWindow, PlayerVoteWindowProps> { }
        public class UserModerationModalWrapper : ModalPropsWrapper<UserModerationModal, UserModerationModalProps> { }
        public class AchievementsModalWrapper : ModalPropsWrapper<AchievementsModal, AchievementsModalProps> { }
        public class ArbitraryClaimUniqueModalWrapper : ModalPropsWrapper<ArbitraryClaimUniqueModal, ArbitraryClaimUniqueModalProps> { }
        public class TradeFinderModalWrapper : ModalPropsWrapper<TradeFinderModal, TradeFinderModalProps> { }
        public class EmblemEditorModalWrapper : ModalPropsWrapper<EmblemEditorModal, EmblemEditorModalProps> { }
        public class TravelerTasksModalWrapper : ModalPropsWrapper<TravelerTasksModal, TravelerTasksModalProps> { }
        public class QuestLogModalWrapper : ModalPropsWrapper<QuestLogModal, QuestLogModalProps> { }
    }

    [RishValueType]
    public struct ModalsState
    {
        public Children interiors;
    }
}