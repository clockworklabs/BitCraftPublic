using System;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class Buff : RishElement<BuffProps>
    {
        protected override Element Render() => StatusEffect.Create(
            type: StatusEffect.Type.Buff,
            name: Props.name,
            description: Props.description,
            iconName: Props.iconName,
            startTime: Props.startTime,
            duration: Props.duration,
            expiredAction: Props.expiredAction,
            context: Props.context);
    }

    [RishValueType]
    public struct BuffProps
    {
        public UIContext context;
        public RishString name;
        public RishString description;
        public RishString iconName;
        public int startTime;
        public int duration;

        [IgnoreComparison]
        public Action expiredAction;
    }
}