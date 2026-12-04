using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class MapScreen : RishElement<MapScreenProps>
        {
            protected override Element Render() => SettingsScreen.Create(
                screenName: "Map",

                categories: new RishList<Category>
                {
                    new()
                    {
                        name = "Map",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.LockMinimap.Name,
                            UserPrefs.ClickToMoveOnMinimap.Name,
                            UserPrefs.AnimateMapTransition.Name,
                        }
                    }
                },
                autoSave: true,
                onOverlay: Props.onOverlay);
        }

        [RishValueType]
        public struct MapScreenProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}