using BitCraft.Spacetime;
using Motion;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlaceableLabels
    {
        public partial class Label : RishElement<LabelProps, LabelState>, IMountingListener, IPropsListener<LabelProps>
        {
            private TweenAnimationId<float> Timer { get; set; }
            private float _timeLeft;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlaceableState.OnUpdate += Sappy.PlaceableState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlaceableState.OnUpdate -= Sappy.PlaceableState_OnUpdate;

                Timer.Stop();
                _timeLeft = 0;
            }

            void IPropsListener<LabelProps>.PropsDidChange(LabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(PlaceableState.Get(Props.entityId));
            }

            void IPropsListener<LabelProps>.PropsWillChange() { }

            protected override Element Render() => State.name.IsEmpty
                ? Element.Null
                : WorldLabel.Create(
                    entityId: Props.entityId,
                    show: Props.show,
                    content: new WorldLabelContent
                    {
                        title = State.name,
                        detail1 = State.ownerUsername,
                        detail2 = !State.timeLeft.IsEmpty ? $"Time left: {{0}}|~{State.timeLeft}" : null,
                        icon = BasicIcons.Drop,
                        green = State.ownerEntityId == Player.LocalEntityId
                    });

            [SapTarget(typeof(RemoteTableHandle<EventContext, PlaceableState>.UpdateEventHandler))]
            private void PlaceableState_OnUpdate(EventContext context, PlaceableState oldRow, PlaceableState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(PlaceableState state)
            {
                Timer.Stop();
                Setter(0);

                var desc = state == null ? null : SpacetimeService.conn.Db.PlaceableDesc.Id.Find(state.PlaceableId);
                if (desc == null)
                {
                    SetName(string.Empty);
                    SetOwnerEntityId(0);
                    return;
                }

                SetName(desc.Name);
                SetOwnerEntityId(state.OwnerEntityId);

                var placeableGrowthDesc = SpacetimeService.conn.Db.PlaceableGrowthDesc.PlaceableId.Find(state.PlaceableId);
                if (placeableGrowthDesc == null || !placeableGrowthDesc.ShowTimeLeft)
                {
                    return;
                }

                var growthTimer = SpacetimeService.conn.Db.PlaceableGrowthTimer.EntityId.Find(state.EntityId);
                if (growthTimer != null)
                {
                    StartCountdown(growthTimer.ScheduledAt.SecondsLeft());
                    return;
                }

                var growthState = SpacetimeService.conn.Db.GrowthState.EntityId.Find(state.EntityId);
                if (growthState == null)
                {
                    return;
                }

                var endMs = growthState.EndTimestamp.MicrosecondsSinceUnixEpoch / 1000;
                StartCountdown((endMs - ServerTime.CurrentTime) / 1000f);
            }

            private void StartCountdown(float secondsLeft)
            {
                Setter(secondsLeft);
                if (secondsLeft > 0f)
                {
                    Timer = DoMotion.Tween(Getter, Setter, 0, secondsLeft, Ease.Linear);
                }
            }

            private float Getter() => _timeLeft;

            private void Setter(float timeLeft)
            {
                _timeLeft = timeLeft;
                SetTimeLeft(timeLeft > 0f ? TimeFormat.Short(timeLeft) : default);
            }

            private async void SetOwnerEntityId(ulong value)
            {
                if (value == State.ownerEntityId) return;

                RishSetOwnerEntityId(value);

                string ownerUsername;
                if (value > 0)
                {
                    if (PlayerUsernameState.TryGet(value, out var owner))
                    {
                        ownerUsername = owner.Username;
                    }
                    else
                    {
                        var result = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {value}");
                        ownerUsername = result.Length > 0 ? result[0].Username : null;
                    }
                }
                else
                {
                    ownerUsername = null;
                }

                SetOwnerUsername(ownerUsername);
            }
        }

        [RishValueType]
        public struct LabelProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct LabelState
        {
            public RishString name;
            public ulong ownerEntityId;
            public RishString ownerUsername;
            public RishString timeLeft;
        }
    }
}