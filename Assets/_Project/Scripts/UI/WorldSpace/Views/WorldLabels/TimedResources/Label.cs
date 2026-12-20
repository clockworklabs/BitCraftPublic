using BitCraft.Spacetime;
using Motion;
using RishUI;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TimedResourceLabels
    {
        public partial class Label : RishElement<LabelProps, LabelState>, IMountingListener, IPropsListener<LabelProps>
        {
            private TweenAnimationId<float> Timer { get; set; }
            private float _timeLeft;

            void IMountingListener.ElementDidMount() { }

            void IMountingListener.ElementWillUnmount()
            {
                Timer.Stop();
                _timeLeft = 0;
                SpacetimeService.conn.Db.ResourceGrowthTimer.OnInsert -= ResourceGrowthTimer_OnInsert;
            }

            void IPropsListener<LabelProps>.PropsDidChange(LabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(ResourceState.Get(Props.entityId));
            }

            void IPropsListener<LabelProps>.PropsWillChange() { }

            protected override Element Render() => !State.timeLeft.IsEmpty
                ? WorldLabel.Create(
                    entityId: Props.entityId,
                    show: Props.show,
                    content: new WorldLabelContent { title = $"{{0}}: {{1}}|~{State.resourceName}|~{State.timeLeft}" },
                    yOffset: 4,
                    color: WorldLabel.Color.Paper)
                : Element.Null;

            private void Setup(ResourceState state)
            {
                SpacetimeService.conn.Db.ResourceGrowthTimer.OnInsert -= ResourceGrowthTimer_OnInsert;
                SetResourceName(state.Resource.Name);

                var timer = SpacetimeService.conn.Db.ResourceGrowthTimer.EntityId.Find(state.EntityId);
                if (timer != null)
                {
                    StartCountdown(timer.ScheduledAt.SecondsLeft());
                    return;
                }

                Timer.Stop();
                _timeLeft = 0;
                SetTimeLeft(default);
                SpacetimeService.conn.Db.ResourceGrowthTimer.OnInsert += ResourceGrowthTimer_OnInsert;
            }

            private void ResourceGrowthTimer_OnInsert(EventContext context, GrowthTimer row)
            {
                if (row.EntityId != Props.entityId)
                {
                    return;
                }

                StartCountdown(row.ScheduledAt.SecondsLeft());
                SpacetimeService.conn.Db.ResourceGrowthTimer.OnInsert -= ResourceGrowthTimer_OnInsert;
            }

            private void StartCountdown(float secondsLeft)
            {
                Timer.Stop();
                Setter(secondsLeft);
                if (secondsLeft > 0)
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
            public RishString timeLeft;
            public RishString resourceName;
        }
    }
}