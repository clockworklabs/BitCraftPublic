using BitCraft.Spacetime;
using Motion;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class RelocationCountdown : RishElement<RelocationCountdownProps, RelocationCountdownState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<int> Countdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert += PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete += PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate += PlayerHousingState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert -= PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete -= PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate -= PlayerHousingState_OnUpdate;

                Countdown.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(PlayerHousingState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (State.secondsLeft <= 0) return Element.Null;

                return BadgeLabel.Create(
                    badge: new SmallBadgeProps
                    {
                        color = SmallBadge.Color.Yellow,
                        icon = BasicIcons.Timer
                    },
                    backgroundFill: true,
                    label: $"{{0}} until moved|~{TimeFormat.Numeric(State.secondsLeft)}");
            }

            private void PlayerHousingState_OnInsert(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(row);
            }
            private void PlayerHousingState_OnDelete(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(null);
            }
            private void PlayerHousingState_OnUpdate(EventContext context, PlayerHousingState oldRow, PlayerHousingState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void Setup(PlayerHousingState state)
            {
                Countdown.Stop();

                int secondsLeft;
                if (state == null)
                {
                    secondsLeft = 0;
                }
                else
                {
                    var lockedUntil = (ulong)state.LockedUntil.MicrosecondsSinceUnixEpoch;
                    var currentTime = (ulong)ServerTime.CurrentTime * 1000;
                    secondsLeft = lockedUntil > currentTime ? Mathf.CeilToInt((lockedUntil - currentTime) * 0.000001f) : 0;
                }
                SetSecondsLeft(secondsLeft);
                if (secondsLeft > 0)
                {
                    Countdown = DoMotion.Tween(GetSecondsLeft, SetSecondsLeft, 0, secondsLeft, Ease.Linear);
                }
            }

            private int GetSecondsLeft() => State.secondsLeft;
        }

        [RishValueType]
        public struct RelocationCountdownProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct RelocationCountdownState
        {
            public int secondsLeft;
        }
    }
}