using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class SelectionMarkers : RishElement
    {
        protected override Element Render()
        {
            return Div.Create(
                className: "selection-markers",
                children: new Children
                {
                    Corner.Create(className: "tl"),
                    Corner.Create(className: "tr"),
                    Corner.Create(className: "br"),
                    Corner.Create(className: "bl")
                });
        }
    }
}