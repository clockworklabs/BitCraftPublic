using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public enum TooltipAnchor { Top, RightTop, RightMiddle, RightBottom, Bottom, LeftBottom, LeftMiddle, LeftTop }

    public partial class GameTooltip : RishElement<GameTooltipProps, GameTooltipState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            UserPrefs.TooltipDelay.ValueChanged += SappyState.SetEnterDelay;
            TooltipsInteractability.OnInteractability.Add(Sappy.SetInteracting);
        }
        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.TooltipDelay.ValueChanged -= SappyState.SetEnterDelay;
            TooltipsInteractability.OnInteractability.Remove(Sappy.SetInteracting);
        }

        protected override Element Render() => Tooltip.Create(
            content: Props.content,
            tooltip: Props.tooltip.IsValid
                ? InternalTooltip.Create(
                    anchor: Props.anchor,
                    content: Props.tooltip,
                    flippedContent: Props.flippedTooltip,
                    interactable: State.interacting)
                : Element.Null,
            enterDelay: State.enterDelay,
            exitDelay: State.interacting ? 0.3f : 0);

        [SapTarget]
        private void SetInteracting(bool value) => RishSetInteracting(value);
    }

    [RishValueType]
    public struct GameTooltipProps
    {
        public Element content;
        public Element tooltip;
        public Element flippedTooltip;
        public TooltipAnchor anchor;
    }

    [RishValueType]
    public struct GameTooltipState
    {
        public float enterDelay;
        public bool interacting;

        [Default]
        private static GameTooltipState Default => new()
        {
            enterDelay = UserPrefs.TooltipDelay,
            interacting = TooltipsInteractability.Interacting
        };
    }
}