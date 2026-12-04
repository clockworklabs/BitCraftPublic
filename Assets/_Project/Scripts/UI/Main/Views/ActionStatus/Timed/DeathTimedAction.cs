using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class DeathTimedAction : RishElement<DeathTimedActionProps>
        {
            protected override Element Render() => TimedAction.Create(
                action: "Stunned",
                startTimeMs: Props.startTimeMs,
                duration: Props.duration,
                countdown: true);
        }

        [RishValueType]
        public struct DeathTimedActionProps
        {
            public long startTimeMs;
            public float duration;
        }
    }
}