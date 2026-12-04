using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class ProgressiveAction : RishElement<ProgressiveActionProps>
        {
            // TODO: Hide when completed
            protected override Element Render() => AbstractAction.Create(
                iconSpriteAddress: Props.iconSpriteAddress,
                iconSize: Props.iconSize,
                tier: Props.tier,
                name: Props.name,
                action: Props.action,
                progressBar: EffortProgressBar.Create(
                    context: UIContext.HUD,
                    value: Props.progress,
                    total: Props.total,
                    hideLabel: Props.hideProgressBarLabel),
                toolType: Props.toolType,
                skillId: Props.skillId,
                duration: Props.duration,
                estimatedTimeLeft: Props.estimatedTimeLeft,
                targetEntityId: Props.targetEntityId);
        }

        [RishValueType]
        public struct ProgressiveActionProps
        {
            public RishString action;
            public RishString name;
            public IconSize iconSize;
            public RishString iconSpriteAddress;
            public Tier tier;
            public int toolType;
            public int skillId;
            public float duration;
            public int progress;
            public float estimatedTimeLeft;
            public int total;
            public bool hideProgressBarLabel;
            public ulong targetEntityId;
        }
    }
}