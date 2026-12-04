using RishUI;
using RishUI.Events;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Body : RishElement<BodyProps>
    {
        private static SapStem OnFocusStem { get; } = new();
        public static SapTargets OnFocus => OnFocusStem.Targets;
        private static SapStem OnBlurStem { get; } = new();
        public static SapTargets OnBlur => OnBlurStem.Targets;

        public Body()
        {
            RegisterCallback<FocusEvent>(Sappy.OnFocusEvt.Callback, EventPhase.TrickleDown);
            RegisterCallback<BlurEvent>(Sappy.OnBlurEvt.Callback, EventPhase.TrickleDown);
        }

        protected override Element Render() => ThemedContainer.Create(
            className: new ClassName
            {
                "body",
                Props.hidden ? "hidden" : string.Empty
            },
            forceDarkMode: Props.forceDarkMode,
            children: Props.children);

        [SapTarget(typeof(EventCallback<FocusEvent>))]
        private void OnFocusEvt(FocusEvent evt)
        {
            if (evt.target is VisualElement visualElement)
            {
                visualElement.RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
            }
            OnFocusStem.Send();
        }

        [SapTarget(typeof(EventCallback<BlurEvent>))]
        private void OnBlurEvt(BlurEvent evt)
        {
            if (evt.target is VisualElement visualElement)
            {
                visualElement.UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
            }

            OnBlurStem.Send();
        }

        [SapTarget(typeof(EventCallback<DetachFromPanelEvent>))]
        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            if (evt.target is VisualElement visualElement)
            {
                visualElement.UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
            }

            OnBlurStem.Send();
        }
    }

    [RishValueType]
    public struct BodyProps
    {
        public bool hidden;
        public bool forceDarkMode;
        public Children children;
    }
}