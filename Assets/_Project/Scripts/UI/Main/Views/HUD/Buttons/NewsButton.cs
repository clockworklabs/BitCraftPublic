using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class NewsButton : RishElement<NoProps, NewsButtonState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                NewsService.Changed += Refresh;
                NewsService.Refresh(true);
                Refresh();
            }

            void IMountingListener.ElementWillUnmount()
            {
                NewsService.Changed -= Refresh;
            }

            protected override Element Render() => SquareButton.Create(
                icon: ModalType.News.GetIcon(),
                tooltipTitle: "News",
                pipCounter: State.unreadCount,
                action: Toggle);

            private void Toggle() => UIState.Toggle(ModalType.News);
            private void Refresh() => SetUnreadCount(NewsService.UnreadCount);
        }

        [RishValueType]
        public struct NewsButtonState
        {
            public int unreadCount;
        }
    }
}