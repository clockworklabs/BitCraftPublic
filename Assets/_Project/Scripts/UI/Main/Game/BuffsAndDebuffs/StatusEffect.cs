using System;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class StatusEffect : RishElement<StatusEffectProps>
    {
        public enum Type
        {
            Buff,
            Debuff
        }

        protected override Element Render() => SmallTooltip.Create(
            content: StatusEffectBody.Create(
                type: Props.type,
                iconName: Props.iconName,
                startTime: Props.startTime,
                duration: Props.duration,
                expiredAction: OnExpiration,
                context: Props.context),
            tooltipContent: StatusEffectTooltip.Create(
                headerText: Props.name,
                descriptionText: Props.description,
                startTime: Props.startTime,
                duration: Props.duration),
            anchor: TooltipAnchor.Top,
            showTip: true);

        private void OnExpiration() => Props.expiredAction?.Invoke();
    }

    [RishValueType]
    public struct StatusEffectProps
    {
        public UIContext context;
        public StatusEffect.Type type;
        public RishString name;
        public RishString description;
        public RishString iconName;
        public int startTime;
        public int duration;

        [IgnoreComparison]
        public Action expiredAction;
    }
}