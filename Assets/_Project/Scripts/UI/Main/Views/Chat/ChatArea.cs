using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea : RishElement<NoProps, ChatAreaState>, IMountingListener
    {
        public enum VisualChannelOptions { Local, General, LookingForGroup, Trade, Count, Targeted }

        void IMountingListener.ElementDidMount()
        {
            UIState.OnModalsStateChanged += OnModalsStateChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnModalsStateChanged -= OnModalsStateChanged;
        }

        protected override Element Render() => VStack.Create(
            name: "chat-area",
            className: new ClassName
            {
                "position-absolute",
                "align-items-start",
                "themed",
                "text-azure"
            },
            gap: 1,
            children: new Children
            {
                State is { focused: true, showingSettings: true }
                    ? Settings.Create(onHeight: SappyState.SetSettingsHeight)
                    : Element.Null,
                State is { focused: true, showingTabSettings: >= 0 }
                    ? TabSettings.Create(tabIndex: State.showingTabSettings, onHeight: SappyState.SetTabSettingsHeight)
                    : Element.Null,
                Chat.Create(focused: State.focused, onSettings: Sappy.ToggleSettings, settingsHeight: (State.showingSettings ? State.settingsHeight + 8 : 0) + (State.showingTabSettings >= 0 ? State.tabSettingsHeight + 8 : 0), onTabSettings: Sappy.ToggleTabSettings)
            });

        [SapTarget]
        private void ToggleSettings() => SetShowingSettings(!State.showingSettings);
        [SapTarget]
        private void ToggleTabSettings(int index) => SetShowingTabSettings(index == State.showingTabSettings ? -1 : index);

        private void OnModalsStateChanged() => SetFocused(UIState.IsOpen(ModalType.Chat));
    }

    [RishValueType]
    public struct ChatAreaState
    {
        public bool focused;
        public bool showingSettings;
        public int showingTabSettings;
        public float settingsHeight;
        public float tabSettingsHeight;

        [Default]
        private static ChatAreaState Default => new() { showingTabSettings = -1 };
    }
}