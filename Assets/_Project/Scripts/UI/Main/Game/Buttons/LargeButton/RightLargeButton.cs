using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class RightLargeButton : RishElement<LargeButtonProps>
    {
        protected override Element Render() => Div.Create(
            className: new ClassName
            {
                "btn-right-large",
                "overflow-hidden"
            },
            children: LargeButton.Create(Props));
    }
}