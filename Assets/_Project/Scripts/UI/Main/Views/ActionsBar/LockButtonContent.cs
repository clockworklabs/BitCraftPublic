using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class LockButtonContent : RishElement<LockButtonContentProps>
        {
            protected override Element Render() => Image.Create(
                className: new ClassName
                {
                    "action-bar-lock-btn",
                    "text-white",
                    Props.status switch
                    {
                        LockButton.InteractionStatus.Normal => "tint-wine--30",
                        LockButton.InteractionStatus.Hovered => "tint-wine--50",
                        LockButton.InteractionStatus.Pressed => "tint-wine--80"
                    },
                    "pointer-detection",
                    "ml-h1"
                },
                spriteAddress: "UI/action-bar-lock-container",
                children: Image.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "m-h1",
                        "justify-content-center",
                        "align-items-center",
                        Props.locked
                            ? "tint-white"
                            : "tint-white--0"
                    },
                    spriteAddress: "UI/action-bar-lock-stroke",
                    children: Icon.Create(
                        size: 3,
                        symbol: Props.locked
                            ? Props.status == LockButton.InteractionStatus.Normal
                                ? BasicIcons.Lock
                                : BasicIcons.Unlocked
                            : Props.status == LockButton.InteractionStatus.Normal
                                ? BasicIcons.Unlocked
                                : BasicIcons.Lock)));
        }

        [RishValueType]
        public struct LockButtonContentProps
        {
            public LockButton.InteractionStatus status;
            public bool locked;
        }
    }
}