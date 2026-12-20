using System;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Pagination : RishElement<PaginationProps>
    {
        protected override Element Render()
        {
            var currentRange = new Vector2Int(Props.pageIndex * Props.itemsPerPage + 1, Mathf.Min(Props.totalItemsCount, (Props.pageIndex + 1) * Props.itemsPerPage));

            var buttonsClassName = Props.totalPages <= 1 ? "display-none" : string.Empty;
            
            return HStack.Create(
                className: "align-items-center",
                gap: 5,
                children: new Children
                {
                    HStack.Create(
                        className: buttonsClassName,
                        gap: 3,
                        children: new Children
                        {
                            SmallButton.Create(
                                action: GoToFirst,
                                disabled: Props.pageIndex <= 0,
                                label: "First",
                                type: SmallButton.Type.Secondary),
                            SmallButton.Create(
                                action: GoToPrevious,
                                disabled: Props.pageIndex <= 0,
                                icon: BasicIcons.ArrowLeft)
                        }),
                    H5.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure"
                        },
                        text: Props.totalItemsCount <= 0 ? "No items" : $"{{0}}-{{1}} of {{2}} items|~{currentRange.x}|~{currentRange.y}|~{Props.totalItemsCount}"),
                    HStack.Create(
                        className: buttonsClassName,
                        gap: 3,
                        children: new Children
                        {
                            SmallButton.Create(
                                action: GoToNext,
                                disabled: Props.pageIndex >= Props.totalPages - 1,
                                icon: BasicIcons.ArrowRight),
                            SmallButton.Create(
                                action: GoToLast,
                                disabled: Props.pageIndex >= Props.totalPages - 1,
                                label: "Last",
                                type: SmallButton.Type.Secondary),
                        })
                });
        }

        private void GoToFirst() => GoTo(0);
        private void GoToLast() => GoTo(Props.totalPages - 1);
        private void GoToPrevious() => GoTo(Props.pageIndex - 1);
        private void GoToNext() => GoTo(Props.pageIndex + 1);

        private void GoTo(int index) => Props.pageChangeAction?.Invoke(Mathf.Clamp(index, 0, Props.totalPages - 1));
    }

    [RishValueType]
    public struct PaginationProps
    {
        public int pageIndex;

        public int totalItemsCount;
        public int itemsPerPage;

        public int totalPages => Mathf.CeilToInt(totalItemsCount / (float)itemsPerPage);

        [IgnoreComparison]
        public Action<int> pageChangeAction;
    }
}