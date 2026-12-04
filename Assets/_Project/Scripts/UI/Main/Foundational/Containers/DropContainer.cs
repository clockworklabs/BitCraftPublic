using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class DropContainer : RishElement<DropContainerProps>
    {
        protected override Element Render()
        {
            var contentDefault = CreateContentElement(SimpleContainer.Color.Default);
            var contentDisabled = CreateContentElement(SimpleContainer.Color.Default);
            var contentValidDrop = CreateContentElement(SimpleContainer.Color.Yellow);
            var contentInvalidDrop = CreateContentElement(SimpleContainer.Color.Red);

            return DropArea<UIPocketKey>.Create(
                dropAction: Props.onDrop,
                canDropAction: Props.canDrop,
                content: Props.disabled ? contentDisabled : contentDefault,
                hoveredAcceptedContent: Props.disabled ? contentDisabled : contentValidDrop,
                hoveredRejectedContent: Props.disabled ? contentDisabled : contentInvalidDrop);
        }

        [RequiresManagedContext]
        private Element CreateContentElement(SimpleContainer.Color color)
        {
            return Div.Create(
                className: new ClassName(Props.containerAttributes.className),
                children: new Children
                {
                    SimpleContainer.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            Props.disabled ? "alpha-3" : string.Empty
                        },
                        color: color),
                    Content.Create(props: Props),
                    Image.Create(
                        className: new ClassName(Props.imageAttributes.className)
                        {
                            "position-absolute",
                            "top-0",
                            "left-50",
                            "translate-middle"
                        },
                        spriteAddress: Props.spriteAddress),
                });
        }

        public partial class Content : RishElement<DropContainerProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 4,
                    className: new ClassName
                    {
                        "p-4",
                        "alpha-100"
                    },
                    children: new Children
                    {
                        H5.Create(
                            className: new ClassName
                            {
                                "pt-3",
                                "text-center"
                            },
                            text: Props.title),
                        Props.content
                    });
            }
        }
    }

    [RishValueType]
    public struct DropContainerProps
    {
        public RishString title;
        public RishString spriteAddress;
        public Element content;

        public bool disabled;

        [IgnoreComparison]
        public Action<UIPocketKey> onDrop;

        [IgnoreComparison]
        public Predicate<UIPocketKey> canDrop;

        [Expand]
        public VisualAttributes containerAttributes;

        [Expand]
        public VisualAttributes imageAttributes;
    }
}