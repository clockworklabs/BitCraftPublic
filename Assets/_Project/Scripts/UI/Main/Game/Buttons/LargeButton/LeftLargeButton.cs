using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class LeftLargeButton : RishElement<LargeButtonProps>
    {
        protected override Element Render() => Div.Create(
            className: new ClassName
            {
                "btn-left-large",
                "overflow-hidden"
            },
            children: LargeButton.Create(Props));
    }
}