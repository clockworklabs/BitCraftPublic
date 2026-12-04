using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class ConceptPortrait : RishElement<ConceptPortraitProps>
        {
            protected override Element Render() => Image.Create(
                className: new ClassName
                {
                    "p-1",
                    "themed",
                    "tint-paper"
                },
                spriteAddress: "UI/target-portrait-container",
                children: Props.conceptFrame);
        }

        [RishValueType]
        public struct ConceptPortraitProps
        {
            public Element conceptFrame;
        }
    }
}