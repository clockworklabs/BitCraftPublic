using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PercentageProgressBar : RishElement<PercentageProgressBarProps>
    {
        protected override Element Render() => ProgressBar.Create(
            context: Props.context,
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            value: Props.value * 0.01f,
            label: $"{{0}}%|~{Props.value}",
            color: Props.value < 100 ? Props.paused ? ProgressBar.Color.Gray : Props.color ?? ProgressBar.Color.Blue : ProgressBar.Color.Green,
            steps: Props.steps);
    }

    [RishValueType]
    public struct PercentageProgressBarProps
    {
        public UIContext context;

        /// <summary>
        /// ProgressBar is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public int value;
        public ProgressBar.Color? color;

        public int steps;

        public bool paused;
    }
}