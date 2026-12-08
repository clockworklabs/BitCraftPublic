using System.Collections.Generic;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class XPNotifications : RishElement<XPNotificationsProps, XPNotificationsState>, IMountingListener, IPropsListener
    {
        private const float DisplaySeconds = 2.5f;
        private readonly List<NotificationDetails> _pending = new();
        private CountdownId _expiration;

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
            _expiration.Stop();
            _pending.Clear();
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
                targetValue: notification.targetValue);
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
            if (State.currentNotification is not NotificationDetails current || current.skillId == notification.skillId)
            {
                SetCurrentNotification(notification);
                // Keep the active skill visible on repeated gains, but let waiting skills take their turn.
                if (_pending.Count == 0) RestartExpiration();
                return;
            }

            for (int i = 0; i < _pending.Count; i++)
            {
                if (_pending[i].skillId != notification.skillId) continue;

                notification.startValue = _pending[i].startValue;
                _pending[i] = notification;
                return;
            }
            _pending.Add(notification);
        }

        private void RestartExpiration()
        {
            _expiration.Stop();
            _expiration = DoMotion.Countdown(DisplaySeconds, Sappy.Dequeue);
        }

        [SapTarget]
        private void Dequeue()
        {
            if (_pending.Count == 0)
            {
                SetCurrentNotification(null);
                return;
            }

            SetCurrentNotification(_pending[0]);
            _pending.RemoveAt(0);
            RestartExpiration();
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