using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class BannerNotifications : RishElement, IMountingListener
    {
        private List<NotificationDetails> Notifications { get; } = new();
        private ulong _notificationId;

        void IMountingListener.ElementDidMount()
        {
            UIState.OnBannerNotification += AddNotification;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnBannerNotification -= AddNotification;
        }

        protected override Element Render()
        {
            if (Notifications.Count == 0)
            {
                return Element.Null;
            }

            var children = new Children();
            for (int i = 0, n = Notifications.Count; i < n; i++)
            {
                var notification = Notifications[i];

                // Trim double-quotes from server errors
                if (notification.text.StartsWith("\""))
                {
                    notification.text = notification.text.value.Remove(0, 1);
                }
                if (notification.text.EndsWith("\""))
                {
                    notification.text = notification.text.value.Remove(notification.text.Length - 1);
                }

                children.Add(Holder.Create(
                    key: notification.key,
                    id: notification.key,
                    position: i,
                    content: Notification.Create(text: notification.text, severity: notification.severity),
                    onExpiration: Remove));
            }

            return Div.Create(
                name: "banner-notifications",
                className: new ClassName
                {
                    "position-absolute",
                    "left-50"
                },
                children: children);
        }

        private void AddNotification(string text, NotificationSeverity severity)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            _notificationId++; // Never reuse a key: an expired holder may still exist until the next render.
            var notification = new NotificationDetails { text = text, key = _notificationId, severity = severity };

            Notifications.Insert(0, notification);
            Dirty();
        }

        private void Remove(ulong id)
        {
            var index = Notifications.FindIndex(n => n.key == id);
            if (index >= 0)
            {
                Notifications.RemoveAt(index);
                Dirty();
            }
        }

        private struct NotificationDetails
        {
            public ulong key;
            public RishString text;
            public NotificationSeverity severity;
        }
    }
}