using System.Collections.Generic;
using RishUI;
using Roots;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class StickyContainer : RishElement<StickyContainerProps>
    {
        private List<Sticky> List { get; } = new();
        private Dictionary<Sticky, StickyData> Dictionary { get; } = new();

        protected override Element Render()
        {
            var stickyChildren = new Children();
            foreach (var sticky in List)
            {
                var data = Dictionary[sticky];
                var localRect = data.localRect;
                if (ContentRect.Contains(localRect.min) && ContentRect.Contains(localRect.max)) continue;
                var rect = data.result;
                stickyChildren.Add(Div.Create(
                    className: "position-absolute",
                    style: new Style
                    {
                        left = rect.xMin,
                        top = rect.yMin,
                        right = rect.xMax,
                        bottom = rect.yMax,
                        width = rect.width,
                        minWidth = rect.width,
                        maxWidth = rect.width,
                        height = rect.height,
                        minHeight = rect.height,
                        maxHeight = rect.height
                    },
                    children: sticky.Props.content));
            }

            return Div.Create(
                attributes: Props.attributes,
                children: new Children
                {
                    Props.children,
                    stickyChildren.IsValid
                        ? Div.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "overflow-hidden",
                                "pointer-none"
                            },
                            children: stickyChildren)
                        : Element.Null
                });
        }

        internal void OnStickyPosition(Sticky sticky, Rect localRect, Rect? limits)
        {
            var found = Dictionary.TryGetValue(sticky, out var stickyData);

            if (found && RishUtils.MemCmp(stickyData.localRect, localRect)) return;

            var clampedRect = localRect;
            if (clampedRect.xMin < 0)
            {
                clampedRect.x = 0;
            }
            if (clampedRect.yMin < 0)
            {
                clampedRect.y = 0;
            }
            var containerRect = ContentRect;
            var containerWidth = containerRect.width;
            if (clampedRect.xMax > containerWidth)
            {
                var overlap = clampedRect.xMax - containerWidth;
                clampedRect.x -= overlap;
            }
            var containerHeight = containerRect.height;
            if (clampedRect.yMax > containerHeight)
            {
                var overlap = clampedRect.yMax - containerHeight;
                clampedRect.y -= overlap;
            }

            if (limits.HasValue)
            {
                var limitsValue = limits.Value;
                if (clampedRect.xMin < limitsValue.xMin)
                {
                    var delta = limitsValue.xMin - clampedRect.xMin;
                    clampedRect.x += delta;
                }
                if (clampedRect.yMin < limitsValue.yMin)
                {
                    var delta = limitsValue.yMin - clampedRect.yMin;
                    clampedRect.y += delta;
                }
                if (clampedRect.xMax > limitsValue.xMax)
                {
                    var delta = clampedRect.xMax - limitsValue.xMax;
                    clampedRect.x -= delta;
                }
                if (clampedRect.yMax > limitsValue.yMax)
                {
                    var delta = clampedRect.yMax - limitsValue.yMax;
                    clampedRect.y -= delta;
                }
            }

            if (found)
            {
                stickyData.localRect = localRect;
                stickyData.clampedRect = clampedRect;
                Dictionary[sticky] = stickyData;
            }
            else
            {
                stickyData = new StickyData
                {
                    sticky = sticky,
                    index = List.Count,
                    localRect = localRect,
                    clampedRect = clampedRect
                };
                Add(stickyData);
            }

            ComputePositions();

            Dirty();
        }

        internal void Unregister(Sticky sticky)
        {
            if (!Dictionary.TryGetValue(sticky, out var data)) return;
            Remove(data);

            Dirty();
        }

        private void ComputePositions()
        {
            var count = List.Count;
            if (count <= 0) return;
            if (count == 1)
            {
                var sticky = List[0];
                var data = Dictionary[sticky];
                data.result = data.clampedRect;
                Dictionary[sticky] = data;
                return;
            }

            // Update all positions. This is slow but I assume we won't have more than 1 sticky element at a time in most cases.
            // TODO: Test
            for (var i = 0; i < count; i++)
            {
                var sticky = List[i];
                var data = Dictionary[sticky];
                var localRect = data.localRect;
                var clampedRect = data.clampedRect;
                var result = clampedRect;
                for (var j = 0; j < count; j++)
                {
                    if (i == j) continue;

                    var otherSticky = List[j];
                    var otherData = Dictionary[otherSticky];
                    var otherClampedRect = otherData.clampedRect;
                    if (!clampedRect.Overlaps(otherClampedRect)) continue;
                    var otherLocalRect = otherData.localRect;
                    if (clampedRect.xMin < otherClampedRect.xMin)
                    {
                        var overlap = localRect.xMax - otherLocalRect.xMin;
                        if (overlap > 0)
                        {
                            result.x -= overlap;
                        }
                    }
                    if (clampedRect.yMin < otherClampedRect.yMin)
                    {
                        var overlap = localRect.yMax - otherLocalRect.yMin;
                        if (overlap > 0)
                        {
                            result.y -= overlap;
                        }
                    }

                    if (clampedRect.xMax > otherClampedRect.xMax)
                    {
                        var overlap = localRect.xMin - otherLocalRect.xMax;
                        if (overlap > 0)
                        {
                            result.x += overlap;
                        }
                    }
                    if (clampedRect.yMax > otherClampedRect.yMax)
                    {
                        var overlap = localRect.yMin - otherLocalRect.yMax;
                        if (overlap > 0)
                        {
                            result.y += overlap;
                        }
                    }
                }
                data.result = result;
                Dictionary[sticky] = data;
            }
        }

        private void Add(StickyData data)
        {
            var sticky = data.sticky;
            List.Add(sticky);
            Dictionary.Add(sticky, data);
        }

        private void Remove(StickyData data)
        {
            var index = data.index;
            var lastIndex = List.Count - 1;
            if (lastIndex >= 0 && lastIndex != index)
            {
                var lastSticky = List[lastIndex];
                var lastData = Dictionary[lastSticky];
                lastData.index = index;
                Dictionary[lastSticky] = lastData;
            }
            List.RemoveAtSwapBack(index);
            Dictionary.Remove(data.sticky);

            ComputePositions();
        }

        private struct StickyData
        {
            public Sticky sticky;
            public int index;
            public Rect clampedRect;
            public Rect localRect;
            public Rect result;
        }
    }

    [RishValueType]
    public struct StickyContainerProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
    }
}