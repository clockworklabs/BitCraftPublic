using BitCraft.Spacetime;
using Motion;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class EvictionCountdown : RishElement<EvictionCountdownProps, EvictionCountdownState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<int> Countdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnInsert += PlayerHousingEvictPlayerTimer_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnDelete += PlayerHousingEvictPlayerTimer_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnUpdate += PlayerHousingEvictPlayerTimer_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnInsert -= PlayerHousingEvictPlayerTimer_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnDelete -= PlayerHousingEvictPlayerTimer_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingEvictPlayerTimer.OnUpdate -= PlayerHousingEvictPlayerTimer_OnUpdate;

                Countdown.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(PlayerHousingEvictPlayerTimer.GetByPlayer(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (State.secondsLeft <= 0) return Element.Null;

                return BadgeLabel.Create(
                    badge: new SmallBadgeProps
                    {
                        color = SmallBadge.Color.Red,
                        icon = BasicIcons.Timer
                    },
                    backgroundFill: true,
                    label: $"{{0}} until eviction|~{TimeFormat.Numeric(State.secondsLeft)}");
            }

            private void PlayerHousingEvictPlayerTimer_OnInsert(EventContext context, PlayerHousingEvictPlayerTimer row)
            {
                if (row.PlayerEntityId != Props.entityId) return;

                Setup(row);
            }
            private void PlayerHousingEvictPlayerTimer_OnDelete(EventContext context, PlayerHousingEvictPlayerTimer row)
            {
                if (row.PlayerEntityId != Props.entityId) return;

                Setup(null);
            }
            private void PlayerHousingEvictPlayerTimer_OnUpdate(EventContext context, PlayerHousingEvictPlayerTimer oldRow, PlayerHousingEvictPlayerTimer newRow)
            {
                if (newRow.PlayerEntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(PlayerHousingEvictPlayerTimer timer)
            {
                var secondsLeft = Mathf.CeilToInt(timer?.ScheduledAt.SecondsLeft() ?? 0);
                SetSecondsLeft(secondsLeft);

                if (secondsLeft <= 0) return;

                Countdown.Stop();
                Countdown = DoMotion.Tween(GetSecondsLeft, SetSecondsLeft, 0, secondsLeft, Ease.Linear);
            }

            private int GetSecondsLeft() => State.secondsLeft;
        }

        [RishValueType]
        public struct EvictionCountdownProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct EvictionCountdownState
        {
            public int secondsLeft;
        }
    }
}