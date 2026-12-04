using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    partial class DragArea
    {
        public partial class Holder : RishElement<HolderProps>, IMountingListener
        {
            private DragArea Area { get; set; }

            public Holder()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange);
            }

            void IMountingListener.ElementDidMount()
            {
                Area = GetFirstAncestorOfType<DragArea>();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Area = null;
            }

            protected override Element Render() => Div.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + "position-absolute",
                style: Props.attributes.style + new Style
                {
                    left = Props.offset.x,
                    top = Props.offset.y,
                    scale = new Vector3(Props.scale.x, Props.scale.y, 1),
                    transformOrigin = new TransformOrigin(0, 0, 0)
                },
                children: Props.content);

            private void OnVisualChange(VisualChangeEvent evt) => Area?.SetContentSize(ContentRect.size);
        }

        [RishValueType]
        public struct HolderProps
        {
            public VisualAttributes attributes;
            public Element content;
            public Vector2 offset;
            public Vector2 scale;
        }
    }
}