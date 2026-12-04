using System.ComponentModel;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class OptionsModal : RishElement<NoProps, OptionsModalState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            PopupEvents.OnPopupClose += OnPopupClose;
        }

        void IMountingListener.ElementWillUnmount()
        {
            PopupEvents.OnPopupClose -= OnPopupClose;
        }

        protected override Element Render()
        {
            Modal.Size size;
            Element content;
            string title;
            string icon;

            switch (State.page)
            {
                case Page.Main:
                    content = OptionsMainPage.Create(toPage: SetPage, onOverlay: SetOverlay);
                    title = null;
                    icon = null;
                    size = Modal.Size.SM;
                    break;
                case Page.Settings:
                    content = SettingsContent.Create(onOverlay: SetOverlay);
                    title = "Settings";
                    icon = null;
                    size = Modal.Size.XXL;
                    break;
                case Page.Onboarding:
                    content = QuestsPage.Create();
                    title = "Tutorial Quests";
                    icon = null;
                    size = Modal.Size.LG;
                    break;
                case Page.ReportBug:
                    content = OptionsBugReportPage.Create();
                    title = OptionsBugReportPage.Title;
                    icon = OptionsBugReportPage.Icon;
                    size = Modal.Size.SM;
                    break;
                default:
                    throw new InvalidEnumArgumentException(State.page.ToString());
            }

            return UniqueModal.Create(
                title: title,
                icon: icon,
                type: ModalType.Options,
                size: size,
                content: content,
                overlay: State.overlay,
                draggable: false,
                alwaysOnTop: true);
        }

        private void OnPopupClose(PopupType type)
        {
            if (type != PopupType.SettingsWindow)
            {
                return;
            }

            // Reset
            SetPage(Page.Main);
        }

        public enum Page
        {
            Main,
            Settings,
            Onboarding,
            ReportBug,
        }
    }

    [RishValueType]
    public struct OptionsModalState
    {
        public OptionsModal.Page page;
        public ModalOverlay overlay;
    }
}