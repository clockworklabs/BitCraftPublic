using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class HyperlinkTooltipsContext
    {
        public partial class Holder : RishElement<HolderProps, HolderState>, IMountingListener
        {
            private const int Margin = 16;
            
            private HyperlinkTooltipsContext Context { get; set; }

            public Holder()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
            }

            void IMountingListener.ElementDidMount()
            {
                Context = GetFirstAncestorOfType<HyperlinkTooltipsContext>();
            }
            void IMountingListener.ElementWillUnmount() { }
            
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "position-absolute",
                    "pointer-none"
                },
                style: new Style
                {
                    top = Props.position.y - Margin,
                    left = Props.position.x + Margin,
                    translate = new Translate(State.offset.x, State.offset.y, 0),
                    visibility = State.visible ? Visibility.Visible : Visibility.Hidden,
                },
                children: ComplexContainer.Create(className: "p-5", borderDetails: RTLDetails.Complex(), context: UIContext.HUD, content: Div.Create(className: "entity-tooltip", children: Props.content)));

            private void OnVisualChange(VisualChangeEvent evt) 
            {
                SetVisible(true);
            
                var offset = Vector2.zero;
                var contextSize = Context.ContentRect.size;
                var localContentRect = Context.WorldToLocal(WorldLayout);
                
                if (localContentRect.xMin < 0)
                {
                    offset.x = -localContentRect.xMin;
                } else if (localContentRect.xMax > contextSize.x)
                {
                    offset.x = contextSize.x - localContentRect.xMax;
                }
                if (localContentRect.yMin < 0)
                {
                    offset.y = -localContentRect.yMin;
                } else if (localContentRect.yMax > contextSize.y)
                {
                    offset.y = contextSize.y - localContentRect.yMax;
                }
                SetOffset(offset);
            }
        }

        [RishValueType]
        public struct HolderProps
        {
            public Vector2 position;
            public Element content;
        }

        [RishValueType]
        public struct HolderState
        {
            public bool visible;
            public Vector2 offset;
        }
    }
}