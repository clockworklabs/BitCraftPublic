using RishUI;
using RishUI.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class Sticky : RishElement<StickyProps>, IMountingListener
    {
        private StickyContainer Container { get; set; }
        private StickyLimits Limits { get; set; }

        void IMountingListener.ElementDidMount()
        {
            Container = GetFirstAncestorOfType<StickyContainer>();

            if (Container == null) return;

            RegisterCallback<VisualChangeEvent>(OnVisualChange);
            var containerVisualParent = Container.GetFirstAncestorOfType<VisualElement>();
            var visualParent = GetFirstAncestorOfType<VisualElement>();
            while (visualParent != null && visualParent != containerVisualParent)
            {
                visualParent.RegisterCallback<GeometryChangedEvent>(OnAncestorGeometryChanged);
                visualParent = visualParent.parent;
            }

            Limits = GetFirstAncestorOfType<StickyLimits>();
        }
        void IMountingListener.ElementWillUnmount()
        {
            if (Container == null) return;

            UnregisterCallback<VisualChangeEvent>(OnVisualChange);
            var containerVisualParent = Container.GetFirstAncestorOfType<VisualElement>();
            var visualParent = GetFirstAncestorOfType<VisualElement>();
            while (visualParent != null && visualParent != containerVisualParent)
            {
                visualParent.UnregisterCallback<GeometryChangedEvent>(OnAncestorGeometryChanged);
                visualParent = visualParent.parent;
            }

            Container.Unregister(this);

            Container = null;
            Limits = null;
        }

        protected override Element Render() => Props.content;

        private void OnVisualChange(VisualChangeEvent _) => ReportPositionUpdate();
        private void OnAncestorGeometryChanged(GeometryChangedEvent _) => ReportPositionUpdate();
        private void ReportPositionUpdate()
        {
            if (Container == null) return;
            var rectInContainer = Container.WorldToLocal(WorldBoundingBox);
            Container.OnStickyPosition(this, rectInContainer, Limits != null ? Container.WorldToLocal(Limits.WorldContentRect) : null);
        }
    }

    [RishValueType]
    public struct StickyProps
    {
        public Element content;
    }
}