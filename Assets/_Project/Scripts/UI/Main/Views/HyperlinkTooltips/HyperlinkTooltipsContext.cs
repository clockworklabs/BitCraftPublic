using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HyperlinkTooltipsContext : RishElement<HyperlinkTooltipsContextProps, HyperlinkTooltipsContextState>
    {
        protected override Element Render()
        {
            var children = new Children { Props.children };
            
            if (!Props.hideTooltips && State.tooltips.Count > 0)
            {
                var tooltip = State.tooltips[^1];
                
                children.Add(Holder.Create(
                    key: tooltip.id,
                    position: tooltip.position,
                    content: tooltip.content));
            }

            return Div.Create(attributes: Props.attributes, children: children);
        }

        internal ulong Show(Element content, Vector2 position) => Show(0, content, position);
        internal ulong Show(ulong id, Element content, Vector2 position)
        {
            if (!content.IsValid) return 0;
            
            var isNew = id == 0;
            if (isNew)
            {
                id = State.tooltips.Count > 0 ? State.tooltips[^1].id - 1 : ulong.MaxValue;
            }

            var data = new TooltipData { id = id, content = content, position = position };

            using (ManagedContext.New())
            {
                var tooltips = new RishList<TooltipData>();
                foreach (var tooltip in State.tooltips)
                {
                    tooltips.Add(tooltip.id == id ? data : tooltip);
                }

                if (isNew)
                {
                    tooltips.Add(data);
                }
                
                SetTooltips(tooltips);
            }

            if (isNew && State.tooltips.Count == 1)
            {
                OnShow(true);
            }

            return id;
        }

        internal bool Hide(ulong id)
        {
            bool removed;
            using (ManagedContext.New())
            {
                var tooltips = new RishList<TooltipData>();
                foreach (var tooltip in State.tooltips)
                {
                    if (tooltip.id == id) continue;
                    tooltips.Add(tooltip);
                }

                removed = State.tooltips.Count > tooltips.Count;
                
                SetTooltips(tooltips);
            }

            if (removed && State.tooltips.Count == 0)
            {
                OnShow(false);
            }

            return removed;
        }

        [RishValueType]
        public struct TooltipData
        {
            public ulong id;
            public Vector2 position;
            public Element content;
        }
    }

    [RishValueType]
    public struct HyperlinkTooltipsContextProps
    {
        [Expand]
        public VisualAttributes attributes;
        public bool hideTooltips;
        public Children children;

        public Action<bool> onShow;
    }

    [RishValueType]
    public struct HyperlinkTooltipsContextState
    {
        public RishList<HyperlinkTooltipsContext.TooltipData> tooltips;
    }
}