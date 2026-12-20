using BitCraft.UI.Randy;
using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft
{
    public partial class MapOptions : RishElement<NoProps, MapOptionsState>, IMountingListener
    {
        public MapOptions()
        {
            RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
        }

        private void OnVisualChange(VisualChangeEvent evt)
        {
            UnregisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
            // Clear initial UI Toolkit focus after the map controls have mounted.
            GetVisualChild()?.schedule.Execute(() =>
            {
                if (GetVisualChild()?.panel?.focusController.focusedElement is VisualElement focused
                    && ContainsInTree(focused))
                {
                    focused.Blur();
                }
            });
        }

        void IMountingListener.ElementDidMount()
        {
            UserPrefs.ShowClaimTrackers.ValueChanged += SappyState.SetShowClaimTrackers;
            SetShowClaimTrackers(UserPrefs.ShowClaimTrackers.Value);
        }

        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.ShowClaimTrackers.ValueChanged -= SappyState.SetShowClaimTrackers;
        }

        protected override Element Render() => ComplexContainer.Create(
            className: new ClassName
            {
                "map-options",
                "position-absolute",
                "mt-3",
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
                    "mx-3",
                    "mb-5",
                },
                children: SettingsControls.Create(
                    autoSave: true,
                    userPrefs: new RishList<RishString>
                    {
                        UserPrefs.ShowBuildingAndDungeonTrackers.Name,
                        UserPrefs.ShowClaimTrackers.Name,
                        State.showClaimTrackers ? UserPrefs.ShowHomesteads.Name : null,
                        State.showClaimTrackers ? UserPrefs.MinimumClaimTier.Name : null,
                        State.showClaimTrackers ? UserPrefs.MaximumClaimTier.Name : null,
                        UserPrefs.ShowDeployableTrackers.Name,
                        UserPrefs.ShowEmpireTerritory.Name,
                        UserPrefs.ShowPlaceableTrackers.Name,
                        UserPrefs.ShowTravelerTrackers.Name,
                        UserPrefs.ShowWatchtowerTrackers.Name,
                        UserPrefs.ShowWind.Name
                    }
                )));
    }

    [RishValueType]
    public struct MapOptionsState
    {
        public bool showClaimTrackers;

        [Default]
        private static MapOptionsState Default => new() { showClaimTrackers = UserPrefs.ShowClaimTrackers.Value };
    }
}