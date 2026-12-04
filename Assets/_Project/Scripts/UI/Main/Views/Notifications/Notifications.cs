using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Notifications : RishElement<NotificationsProps, NotificationsState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            CameraController.Instance.OnMap += SetIsMapOpen;
        }
        void IMountingListener.ElementWillUnmount()
        {
            CameraController.Instance.OnMap -= SetIsMapOpen;
        }

        protected override Element Render() => Div.Create(
            name: "notifications",
            className: new ClassName
            {
                "absolute-fill",
                "m-3"
            },
            children: new Children
            {
                Props.gameLoaded
                    ? new Children
                    {
                        LootNotifications.Create(visible: !State.isMapOpen),
                        QueuedNotifications.Create(visible: !State.isMapOpen),
                        HeroNotifications.Create(visible: !State.isMapOpen),
                        CollapsingRuinNotification.Create(),
                        EmpireEventNotification.Create(), // TODO: Pass down isMapOpen
                        RegionTravelEventNotification.Create(visible: !State.isMapOpen),
                        LocationNotifications.Create(visible: !State.isMapOpen),
                        TradeRequests.Create()
                    }
                    : Children.Null,
                BannerNotifications.Create()
            });
    }

    [RishValueType]
    public struct NotificationsProps
    {
        public bool gameLoaded;
    }

    [RishValueType]
    public struct NotificationsState
    {
        public bool isMapOpen;

        [Default]
        private static NotificationsState Default => new()
        {
            isMapOpen = CameraController.Instance.ShowingMap
        };
    }
}