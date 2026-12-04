using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class Divider : RishElement
        {
            protected override Element Render() => Image.Create(
                className: new ClassName
                {
                    "hud-divider",
                    "mx-1",
                    "tint-white--20"
                },
                spriteAddress: "UI/hud-button-divider");
        }
    }
}