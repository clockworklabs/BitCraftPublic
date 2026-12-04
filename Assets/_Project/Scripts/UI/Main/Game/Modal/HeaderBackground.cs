using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Modal
    {
        public partial class HeaderBackground : RishElement<HeaderBackgroundProps>
        {
            protected override Element Render() => Image.Create(
                className: "header-background",
                spriteAddress: Props.modalSize switch
                {
                    Size.XS => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-xsmall-withsubtitle-focused"
                            : "UI/modal-header-xsmall-focused"
                        : Props.tall
                            ? "UI/modal-header-xsmall-withsubtitle-unfocused"
                            : "UI/modal-header-xsmall-unfocused",
                    Size.SM => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-small-withsubtitle-focused"
                            : "UI/modal-header-small-focused"
                        : Props.tall
                            ? "UI/modal-header-small-withsubtitle-unfocused"
                            : "UI/modal-header-small-unfocused",
                    Size.MD => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-medium-withsubtitle-focused"
                            : "UI/modal-header-medium-focused"
                        : Props.tall
                            ? "UI/modal-header-medium-withsubtitle-unfocused"
                            : "UI/modal-header-medium-unfocused",
                    Size.LG => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-large-withsubtitle-focused"
                            : "UI/modal-header-large-focused"
                        : Props.tall
                            ? "UI/modal-header-large-withsubtitle-unfocused"
                            : "UI/modal-header-large-unfocused",
                    Size.XL => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-xlarge-withsubtitle-focused"
                            : "UI/modal-header-xlarge-focused"
                        : Props.tall
                            ? "UI/modal-header-xlarge-withsubtitle-unfocused"
                            : "UI/modal-header-xlarge-unfocused",
                    Size.XXL => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-xxlarge-withsubtitle-focused"
                            : "UI/modal-header-xxlarge-focused"
                        : Props.tall
                            ? "UI/modal-header-xxlarge-withsubtitle-unfocused"
                            : "UI/modal-header-xxlarge-unfocused",
                    Size.XXXL => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-xxxlarge-withsubtitle-focused"
                            : "UI/modal-header-xxxlarge-focused"
                        : Props.tall
                            ? "UI/modal-header-xxxlarge-withsubtitle-unfocused"
                            : "UI/modal-header-xxxlarge-unfocused",
					Size.XXXXL => Props.focused
                        ? Props.tall
                            ? "UI/modal-header-xxxxlarge-withsubtitle-focused"
                            : "UI/modal-header-xxxxlarge-focused"
                        : Props.tall
                            ? "UI/modal-header-xxxxlarge-withsubtitle-unfocused"
                            : "UI/modal-header-xxxxlarge-unfocused",
                });
        }

        [RishValueType]
        public struct HeaderBackgroundProps
        {
            public Size modalSize;
            public bool tall;
            public bool focused;
        }
    }
}