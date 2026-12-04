using System.Collections.Generic;
using BitCraft.UI.Randy;
using RishUI;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft
{
    public partial class HoverContext : RishElement<HoverContextProps>, IManualState
    {
        private HashSet<Selectable> HoverSet { get; } = new();
        private Stack<Selectable> HoverStack { get; } = new();
        private ulong HoverKey { get; set; }

        void IManualState.Restart()
        {
            HoverSet.Clear();
            HoverStack.Clear();
            HoverKey = 0;
        }

        protected override Element Render()
        {
            var content = Props.children;

            var hover = Element.Null;
            if (!Props.hideMarkers)
            {
                if (HoverStack.Count > 0)
                {
                    var hovered = HoverStack.Peek();

                    // TODO: Support transformed elements
                    var localRect = WorldToLocal(hovered.WorldBoundingBox);

                    hover = Div.Create(
                        key: HoverKey,
                        className: "pointer-none",
                        style: new Style
                        {
                            position = Position.Absolute,
                            left = localRect.x,
                            width = localRect.width,
                            top = localRect.y,
                            height = localRect.height,
                        },
                        children: HoverMarkers.Create());
                }
            }

            return Div.Create(attributes: Props.attributes, children: new Children { content, hover });
        }

        internal void ShowHover(Selectable element)
        {
            var forceRender = false;
            if (HoverSet.Contains(element))
            {
                if (HoverStack.Peek() == element)
                {
                    forceRender = true;
                }
            }
            else
            {
                HoverKey++;

                HoverSet.Add(element);
                HoverStack.Push(element);
                forceRender = true;
            }

            if (forceRender)
            {
                Dirty();
            }
        }

        internal void HideHover(Selectable element)
        {
            if (!HoverSet.Remove(element))
            {
                return;
            }

            var forceRender = false;
            while (HoverStack.Count > 0 && !HoverSet.Contains(HoverStack.Peek()))
            {
                HoverStack.Pop();
                if (HoverStack.Count > 0)
                {
                    HoverKey++;
                }
                forceRender = true;
            }

            if (forceRender)
            {
                Dirty();
            }
        }
    }

    [RishValueType]
    public struct HoverContextProps
    {
        [Expand]
        public VisualAttributes attributes;
        public Children children;
        public bool hideMarkers;
    }
}