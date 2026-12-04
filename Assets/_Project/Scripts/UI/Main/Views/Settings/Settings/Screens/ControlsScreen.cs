using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class ControlsScreen : RishElement<ControlsScreenProps>
        {
            protected override Element Render() => SettingsScreen.Create(
                screenName: "Controls",
                categories: new RishList<Category>
                {
                    new()
                    {
                        name = "General",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.InvertedXAxis.Name,
                            UserPrefs.InvertedYAxis.Name,
                            UserPrefs.CameraPanSensitivity.Name,
                            UserPrefs.CameraPanSmoothing.Name,
                            UserPrefs.MouseWheelSensitivity.Name
                        }
                    },
                },
                onOverlay: Props.onOverlay);
        }

        [RishValueType]
        public struct ControlsScreenProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}