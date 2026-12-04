using System.Collections.Generic;
using BitCraft.UI.Randy;
using RishUI;
using Roots;
using Unity.Collections;
using UnityEngine.UIElements;

namespace BitCraft
{
    public partial class SelectorContext : RishElement<SelectorContextProps>, IManualState
    {
        private HashSet<Selectable> SelectionSet { get; } = new();
        private List<Selectable> SelectionList { get; } = new();
        private ulong SelectionKey { get; set; }

        void IManualState.Restart()
        {
            SelectionSet.Clear();
            SelectionList.Clear();
            SelectionKey = 0;
        }

        protected override Element Render()
        {
            var content = Props.children;

            var selection = new Children();
            foreach (var element in SelectionList)
            {
                var localRect = WorldToLocal(element.WorldBoundingBox);

                selection.Add(Div.Create(
                    key: SelectionKey,
                    className: "pointer-none",
                    style: new Style
                    {
                        position = Position.Absolute,
                        left = localRect.x,
                        width = localRect.width,
                        top = localRect.y,
                        height = localRect.height,
                    },
                    children: SelectionMarkers.Create()));
            }

            return Div.Create(attributes: Props.attributes, children: new Children { content, selection });
        }

        internal void ShowSelection(Selectable element)
        {
            if (!SelectionSet.Contains(element))
            {
                SelectionKey++;

                SelectionSet.Add(element);
                SelectionList.Add(element);
            }

            Dirty();
        }

        internal void HideSelection(Selectable element)
        {
            if (!SelectionSet.Remove(element))
            {
                return;
            }

            SelectionList.RemoveSwapBack(element);

            Dirty();
        }
    }

    [RishValueType]
    public struct SelectorContextProps
    {
        [Expand]
        public VisualAttributes attributes;
        public Children children;
        public bool hideMarkers;
    }
}