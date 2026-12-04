using System;

namespace BitCraft.UI.Randy
{
    /// <summary>
    /// Used to identify any element that can appear on the screen and be dismissed. This includes Windows, dialogs, NPC Dialogues, notifications, alerts, warnings etc.
    /// This is then used by various systems (such as audio) to perform actions when the popup opens or closes.
    /// </summary>
    public enum PopupType
    {
        Unassigned = 0,
        NpcDialogue = 1,
        Window = 2,
        PlayerInventoryWindow = 3,
        CharacterWindow = 5,
        ClaimsWindow = 6,
        CompendiumWindow = 7,
        SettingsWindow = 8,
        VaultWindow = 9,
        BannerNotificationError = 10,
        ItemGainedNotification = 11,
        RecipeDiscoveredNotification = 12,
        GainedXPNotification = 13,
        TradeOfferNotification = 14,
        Takeover = 15,
        ConstructionMenu = 16,
        ProjectSite = 17,
        CraftingWindow = 18,
        WorldContextMenu = 19,
        HeroNotification = 20,
        EmpireWindow = 21,
        BannerNotificationInfo = 22,
        BannerNotificationActionDenied = 23,
        QuestLogWindow = 24,
    }

    public static class PopupEvents
    {
        public static event Action<PopupType> OnPopupOpen;
        public static event Action<PopupType> OnPopupClose;

        public static void RaiseOpenEvent(PopupType eventType)
        {
            OnPopupOpen?.Invoke(eventType);
        }

        public static void RaiseCloseEvent(PopupType eventType)
        {
            OnPopupClose?.Invoke(eventType);
        }

        public static void RaiseModalEvent(ModalType windowType, bool open)
        {
            PopupType popup = DeterminePopup(windowType);

            if (open)
                RaiseOpenEvent(popup);
            else
                RaiseCloseEvent(popup);
        }

        private static PopupType DeterminePopup(ModalType windowType)
        {
            switch (windowType)
            {
                case ModalType.Vault:
                    return PopupType.VaultWindow;

                case ModalType.Character:
                    return PopupType.CharacterWindow;

                case ModalType.Build:
                    return PopupType.ConstructionMenu;

                case ModalType.Inventory:
                    return PopupType.PlayerInventoryWindow;

                case ModalType.Compendium:
                    return PopupType.CompendiumWindow;

                case ModalType.Claims:
                    return PopupType.ClaimsWindow;

                case ModalType.Options:
                    return PopupType.SettingsWindow;

                case ModalType.Chat:
                    return PopupType.Unassigned;

                case ModalType.PlayerVote:
                    return PopupType.Window;

                case ModalType.Empire:
                    return PopupType.EmpireWindow;

                case ModalType.QuestLog:
                    return PopupType.QuestLogWindow;

                case ModalType.Count:
                    return PopupType.Window;

                case ModalType.None:
                    return PopupType.Window;

                default:
                    return PopupType.Window;
            }
        }
    }
}