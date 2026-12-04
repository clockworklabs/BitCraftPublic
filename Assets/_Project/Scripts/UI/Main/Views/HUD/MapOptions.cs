using BitCraft.UI.Randy;
using RishUI;
using Roots;

namespace BitCraft
{
    public partial class MapOptions : RishElement
    {
        protected override Element Render() => ComplexContainer.Create(
            className: new ClassName
            {
                "map-options",
                "position-absolute",
                "m-3",
                "right-0"
            },
            context: UIContext.HUD,
            borderDetails: RTLDetails.Simple(),
            title: "Map Options",
            content: Div.Create(
                className: new ClassName
                {
                    "themed",
                    "text-azure",
                    "mt-3",
                    "mx-5",
                    "mb-5",
                },
                children: SettingsControls.Create(
                    autoSave: true,
                    userPrefs: new RishList<RishString>
                    {
                        UserPrefs.ShowBuildingAndDungeonTrackers.Name,
                        UserPrefs.ShowClaimTrackers.Name,
                        UserPrefs.ShowDeployableTrackers.Name,
                        UserPrefs.ShowEmpireTerritory.Name,
                        UserPrefs.ShowPlaceableTrackers.Name,
                        UserPrefs.ShowTravelerTrackers.Name,
                        UserPrefs.ShowWatchtowerTrackers.Name,
                        UserPrefs.ShowWind.Name
                    }
                )));
    }
}