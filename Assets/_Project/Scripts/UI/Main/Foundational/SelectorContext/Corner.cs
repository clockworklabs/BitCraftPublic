using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class SelectionMarkers
    {
        public partial class Corner : RishElement<CornerProps>
        {
            protected override Element Render() => Image.Create(
                spriteAddress: "UI/corner-bracket-container",
                className: new ClassName
                {
                    "corner-bracket-container",
                    "themed",
                    "tint-white",
                    Props.className
                },
                children: Image.Create(
                    spriteAddress: "UI/corner-bracket",
                    className: new ClassName
                    {
                        "corner-bracket",
                        "themed",
                        "tint-azure",
                        Props.className
                    }));
        }

        [RishValueType]
        public struct CornerProps
        {
            public ClassName className;
        }
    }
}