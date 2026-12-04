using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class TeleportTimedAction : RishElement<TeleportTimedActionProps>
        {
            protected override Element Render() => TimedAction.Create(
                action: "Teleporting",
                startTimeMs: Props.startTimeMs,
                duration: Props.duration);
        }

        [RishValueType]
        public struct TeleportTimedActionProps
        {
            public long startTimeMs;
            public float duration;
        }
    }
}