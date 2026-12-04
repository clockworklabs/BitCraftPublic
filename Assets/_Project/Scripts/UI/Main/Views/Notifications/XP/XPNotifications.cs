using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class XPNotifications : RishElement<XPNotificationsProps, XPNotificationsState>, IMountingListener, IPropsListener
    {
        public enum Position { HUD, NameTag }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate += Sappy.OnExperienceUpdate;
            UserPrefs.ShowExperienceBarOnCharacter.ValueChanged += Sappy.OnPositionPrefChanged;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= Sappy.OnExperienceUpdate;
            UserPrefs.ShowExperienceBarOnCharacter.ValueChanged -= Sappy.OnPositionPrefChanged;
        }

        void IPropsListener.PropsDidChange()
        {
            OnPositionPrefChanged(UserPrefs.ShowExperienceBarOnCharacter);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (State.currentNotification == null || (Props.position == Position.NameTag && !State.show)) return Element.Null;

            var notification = State.currentNotification.Value;

            return Notification.Create(
                key: (ulong)notification.skillId,
                className: Props.position switch
                {
                    Position.HUD => new ClassName
                    {
                        "xp-hud-notification",
                        State.show
                            ? "xp-hud-bar-notification"
                            : null,
                        "position-absolute"
                    },
                    Position.NameTag => new ClassName
                    {
                        "name-tag-xp-bar",
                        "mt-2"
                    }
                },
                type: Props.position switch
                {
                    Position.HUD => State.show
                        ? Notification.Type.FullHUD
                        : Notification.Type.CompressedHUD,
                    Position.NameTag => Notification.Type.NameTag
                },
                skillId: notification.skillId,
                startValue: notification.startValue,
                targetValue: notification.targetValue,
                onExpiration: Sappy.Dequeue);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ExperienceState>.UpdateEventHandler))]
        private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldState, ExperienceState newState)
        {
            if (Player.LocalEntityId != newState.EntityId) return;

            var oldStacks = oldState.ExperienceStacks;
            var newStacks = newState.ExperienceStacks;
            for (int i = 0, n = newStacks.Count; i < n; i++)
            {
                var oldXp = oldStacks[i];
                var newXp = newStacks[i];

                if (oldXp.Quantity >= newXp.Quantity)
                {
                    continue;
                }

                Enqueue(new NotificationDetails
                {
                    skillId = newXp.SkillId,
                    startValue = oldXp.Quantity,
                    targetValue = newXp.Quantity
                });
            }
        }

        [SapTarget]
        private void OnPositionPrefChanged(bool newValue) => SetShow(Props.position switch
        {
            Position.HUD => !newValue,
            Position.NameTag => newValue
        });

        private void Enqueue(NotificationDetails notification)
        {
            using (ManagedContext.New())
            {
                var notifications = new RishList<NotificationDetails> { State.notifications };

                if (notifications.Count > 0)
                {
                    var latestIndex = notifications.Count - 1;
                    var latest = notifications[latestIndex];
                    if (latest.skillId == notification.skillId)
                    {
                        notifications[latestIndex] = new NotificationDetails
                        {
                            skillId = notification.skillId,
                            startValue = latest.startValue,
                            targetValue = notification.targetValue
                        };
                    }
                }
                else
                {
                    notifications.Add(notification);
                }

                SetNotifications(notifications);
                if (State.currentNotification == null)
                {
                    Dequeue();
                }
            }
        }

        [SapTarget]
        private void Dequeue()
        {
            if (State.notifications.Count <= 0)
            {
                SetCurrentNotification(null);
                return;
            }
            SetCurrentNotification(State.notifications[0]);

            using (ManagedContext.New())
            {
                var notifications = new RishList<NotificationDetails>();
                for (int i = 1, n = State.notifications.Count; i < n; i++)
                {
                    notifications.Add(State.notifications[i]);
                }
                SetNotifications(notifications);
            }
        }
    }

    [RishValueType]
    public struct XPNotificationsProps
    {
        public XPNotifications.Position position;
    }

    [RishValueType]
    public struct XPNotificationsState
    {
        public bool show;
        public RishList<NotificationDetails> notifications;
        public NotificationDetails? currentNotification;
    }

    [RishValueType]
    public struct NotificationDetails
    {
        public int skillId;
        public int startValue;
        public int targetValue;
    }

}