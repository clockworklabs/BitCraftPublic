using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EffortProgressBar : RishElement<EffortProgressBarProps>
    {
        protected override Element Render() => ProgressBar.Create(
            context: Props.context,
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            value: Props.value / (float)Props.total,
            label: !Props.hideLabel ? $"{{0}}/{{1}}|~{Props.value}|~{Props.total}" : string.Empty,
            barStyle: Props.barStyle,
            color: Props.paused ? ProgressBar.Color.Gray : Props.color ?? ProgressBar.Color.Blue,
            borderColor: Props.borderColor,
            animationType: Props.animationType,
            invertedFill: Props.invertedFill,
            steps: Props.steps);
    }

    [RishValueType]
    public struct EffortProgressBarProps
    {
        public UIContext context;

        /// <summary>
        /// ProgressBar is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public int value;
        public int total;
        public ProgressBar.BarStyle barStyle;
        public ProgressBar.Color? color;
        public ProgressBar.BorderColor borderColor;
        public ProgressBar.AnimationType animationType;

        public bool invertedFill;

        public int steps;

        public bool paused;
        public bool hideLabel;
    }
}