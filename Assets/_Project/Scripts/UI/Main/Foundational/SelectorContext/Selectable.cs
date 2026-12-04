using System;
using RishUI;
using RishUI.Events;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Selectable : RishElement<SelectableProps>, IMountingListener, IPropsListener
    {
        private HoverContext HoverContext { get; set; }
        private SelectorContext SelectorContext { get; set; }

        private bool Hovering { get; set; }

        public Selectable()
        {
            RegisterCallback<HoverStartEvent>(OnHoverStart, EventPhase.AtTargetOnly);
            RegisterCallback<HoverEndEvent>(OnHoverEnd, EventPhase.AtTargetOnly);

            RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        void IMountingListener.ElementDidMount()
        {
            HoverContext = GetFirstAncestorOfType<HoverContext>();
            SelectorContext = GetFirstAncestorOfType<SelectorContext>();

            var parent = GetFirstAncestorOfType<VisualElement>();
            while (parent != null)
            {
                parent.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);

                parent = parent.parent;
            }
        }
        void IMountingListener.ElementWillUnmount()
        {
            HideHoverMarkers();
            Hovering = false;

            HideSelectionMarkers();

            var parent = GetFirstAncestorOfType<VisualElement>();
            while (parent != null)
            {
                parent.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);

                parent = parent.parent;
            }
        }

        void IPropsListener.PropsDidChange()
        {
            Refresh();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => AbstractButton.Create(type: Props.buttonType, normal: Props.content, action: SappyProps.Action);


        private void Refresh()
        {
            var enabled = !Props.disabled;

            if (Hovering)
            {
                if (enabled)
                {
                    ShowHoverMarkers();
                }
                else
                {
                    Hovering = false;
                    HideHoverMarkers();
                }
            }

            if (Props.selected && enabled)
            {
                ShowSelectionMarkers();
                HideHoverMarkers();
            }
            else
            {
                HideSelectionMarkers();
            }
        }

        private void OnHoverStart(HoverStartEvent evt)
        {
            if (Props.disabled)
            {
                return;
            }

            Hovering = true;

            ShowHoverMarkers();
            HideSelectionMarkers();
        }
        private void OnHoverEnd(HoverEndEvent evt)
        {
            if (Props.disabled)
            {
                return;
            }

            Hovering = false;

            HideHoverMarkers();
            if (Props.selected)
            {
                ShowSelectionMarkers();
            }
        }

        private void OnGeometryChanged(GeometryChangedEvent evt) => Refresh();

        private void ShowHoverMarkers() => HoverContext?.ShowHover(this);
        private void HideHoverMarkers() => HoverContext?.HideHover(this);

        private void ShowSelectionMarkers() => SelectorContext?.ShowSelection(this);
        private void HideSelectionMarkers() => SelectorContext?.HideSelection(this);
    }

    [RishValueType]
    public struct SelectableProps
    {
        public bool disabled;

        public bool selected;
        public Element content;

        public ButtonType buttonType;

        [IgnoreComparison]
        public Action action;
    }
}