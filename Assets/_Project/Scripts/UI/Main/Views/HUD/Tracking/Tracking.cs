using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class Tracking : RishElement
        {
            protected override Element Render() => VScrollView.Create(
                context: UIContext.HUD,
                className: "flex-grow-1",
                gap: 1,
                children: new Children
                {
                    QuestList.Create(),
                    ProspectingList.Create(),
                    CompendiumEntities.Create()
                });
        }
    }
}