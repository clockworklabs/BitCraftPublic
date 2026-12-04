using System;
using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class FadeDiv : RishElement<FadeProps, FadeState>, IPropsListener<FadeProps>
    {
        public enum Preset { Slow, Fast, Immediate }

        void IPropsListener<FadeProps>.PropsDidChange(FadeProps? prev)
        {
            if (prev.HasValue)
            {
                var prevValue = prev.Value;
                if (prevValue.visible != Props.visible)
                {
                    SetVisible(prevValue.visible);
                }
            }
        }
        void IPropsListener<FadeProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var tween = new Tween
            {
                ease = Ease.Back,
                duration = Props.duration ?? Props.preset switch
                {
                    Preset.Slow => 1,
                    Preset.Fast => 0.3f,
                    Preset.Immediate => 0
                }
            };
            var transition = new Transition(tween);

            return MotionDiv.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                initial: new Initial { opacity = 0 },
                animate: new Target { opacity = Props.visible ? 1 : 0, transition = transition },
                exit: new Target { opacity = Props.fadeOnUnmount ? 0 : null, transition = transition },
                onAnimateComplete: OnAnimateComplete,
                onExitComplete: OnExitComplete,
                children: Props.keepChildrenWhenInvisible || Props.visible || State.visible
                    ? Props.children
                    : Element.Null);
        }

        private void OnAnimateComplete()
        {
            SetVisible(Props.visible);
            Props.onAnimateComplete?.Invoke();
        }

        private void OnExitComplete() => Props.onAnimateComplete?.Invoke();
    }

    [RishValueType]
    public struct FadeProps
    {
        [Expand]
        public VisualAttributes attributes;

        public bool visible;
        public bool fadeOnUnmount;
        public bool keepChildrenWhenInvisible;
        public FadeDiv.Preset preset;
        public float? duration;
        public Children children;

        [IgnoreComparison]
        public Action onAnimateComplete;
    }

    [RishValueType]
    public struct FadeState
    {
        public bool visible;
    }
}