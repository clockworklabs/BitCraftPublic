using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ComplexContainer : RishElement<ComplexContainerProps>
    {
        protected override Element Render()
        {
            var inModal = Props.context == UIContext.Modal;

            var hasHeader = !Props.title.IsEmpty;

            var border = RTLSquare.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "m-1",
                    "pointer-none",
                    GetBorderColorClassName(inModal)
                },
                details: Props.borderDetails);

            var attributes = Props.attributes + new ClassName
            {
                $"complex-container-{{0}}|~{Props.borderDetails.v}",
                GetBackgroundColorClassName(inModal)
            };

            var header = hasHeader
                ? Image.Create(
                    className: new ClassName
                    {
                        "container-header",
                        "tint-azure",
                        "text-paper",
                        "text-middle-center",
                        "align-items-center",
                        "justify-content-center",
                        "mb-3"
                    },
                    spriteAddress: "UI/container-header-container",
                    children: H6.Create(text: Props.title))
                : Element.Null;

            // return Square.Create(
            //     radius: 3,
            //     name: attributes.name,
            //     className: attributes.className,
            //     style: attributes.style,
            //     children: new Children
            //     {
            //         header,
            //         Div.Create(
            //             className: new ClassName
            //             {
            //                 contentClassName,
            //                 "pt-3"
            //             },
            //             children: Props.content),
            //         border
            //     });

            return Square.Create(
                radius: 3,
                name: attributes.name,
                className: attributes.className,
                style: attributes.style,
                children: new Children
                {
                    header,
                    Props.renderContentOverBorder ? border : Props.content,
                    Props.renderContentOverBorder ? Props.content : border,
                });
        }

        [RequiresManagedContext]
        public static ClassName GetBackgroundColorClassName(ComplexContainerProps props) => GetBackgroundColorClassName(props.context == UIContext.Modal);
        [RequiresManagedContext]
        public static ClassName GetBackgroundColorClassName(bool inModal) => new()
        {
            "themed",
            inModal
                ? "tint-white--5"
                : new ClassName
                {
                    "tint-white--60",
                    "dm-tint-wine--95"
                }
        };

        [RequiresManagedContext]
        public static ClassName GetBorderColorClassName(ComplexContainerProps props) => GetBorderColorClassName(props.context == UIContext.Modal);
        [RequiresManagedContext]
        public static ClassName GetBorderColorClassName(bool inModal) => new()
        {
            "themed",
            inModal
                ? "tint-sand--5"
                : new ClassName
                {
                    "tint-wine--20",
                    "dm-tint-jasmine--10"
                }
        };
    }

    [RishValueType]
    public struct ComplexContainerProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;
        public Element content;
        public RTLDetails borderDetails;
        public RishString title;
        public bool renderContentOverBorder;

        public ComplexContainerProps(ComplexContainerProps other)
        {
            attributes = other.attributes;
            context = other.context;
            content = other.content;
            borderDetails = other.borderDetails;
            title = other.title;
            renderContentOverBorder = other.renderContentOverBorder;
        }
    }
}