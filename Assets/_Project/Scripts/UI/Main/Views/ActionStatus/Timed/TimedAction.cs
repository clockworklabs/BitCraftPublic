using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class TimedAction : RishElement<TimedActionProps>
        {
            // TODO: Hide when completed
            protected override Element Render() => AbstractAction.Create(
                name: Props.name,
                action: Props.action,
                iconSize: Props.iconSize,
                iconSpriteAddress: Props.iconSpriteAddress,
                tier: Props.tier,
                progressBar: TimerBar.Create(
                    startTimeMs: Props.startTimeMs,
                    duration: Props.duration,
                    grow: !Props.countdown),
                toolType: Props.toolType,
                skillId: Props.skillId,
                hidePower: Props.hidePower,
                targetEntityId: Props.targetEntityId);
        }

        [RishValueType]
        public struct TimedActionProps
        {
            public RishString action;
            public RishString name;
            public IconSize iconSize;
            public RishString iconSpriteAddress;
            public Tier tier;
            public long startTimeMs;
            public float duration;
            public bool countdown;
            public int toolType;
            public int skillId;
            public ulong targetEntityId;
            public bool hidePower;
        }
    }
}
