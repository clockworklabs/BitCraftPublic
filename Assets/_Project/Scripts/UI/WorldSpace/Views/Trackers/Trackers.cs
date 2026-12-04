using RishUI;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Trackers : RishElement<TrackersProps, TrackersState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            UserPrefs.ShowClaimTrackers.ValueChanged += SappyState.SetShowClaimTrackers;
            UserPrefs.ShowBuildingAndDungeonTrackers.ValueChanged += SappyState.SetShowBuildingAndDungeonTrackers;
            UserPrefs.ShowPlaceableTrackers.ValueChanged += SappyState.SetShowPlaceableTrackers;
            UserPrefs.ShowDeployableTrackers.ValueChanged += SappyState.SetShowDeployableTrackers;
            UserPrefs.ShowTravelerTrackers.ValueChanged += SappyState.SetShowTravelerTrackers;
            UserPrefs.ShowWatchtowerTrackers.ValueChanged += SappyState.SetShowWatchtowerTrackers;
        }

        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.ShowClaimTrackers.ValueChanged -= SappyState.SetShowClaimTrackers;
            UserPrefs.ShowBuildingAndDungeonTrackers.ValueChanged -= SappyState.SetShowBuildingAndDungeonTrackers;
            UserPrefs.ShowPlaceableTrackers.ValueChanged -= SappyState.SetShowPlaceableTrackers;
            UserPrefs.ShowDeployableTrackers.ValueChanged -= SappyState.SetShowDeployableTrackers;
            UserPrefs.ShowTravelerTrackers.ValueChanged -= SappyState.SetShowTravelerTrackers;
            UserPrefs.ShowWatchtowerTrackers.ValueChanged -= SappyState.SetShowWatchtowerTrackers;
        }

        protected override Element Render() => Div.Create(
            name: "map-trackers",
            className: "absolute-fill",
            children: new Children {
                ClaimTrackers.Create(showTrackers: Props.showTrackers, hidePlayerClaims: !State.showClaimTrackers),
                //RuinTrackers.Create(master: !Props.minimap, showTrackers: Props.showTrackers), //Disabled for now since there's no ruins. Make sure to filter out dungeons if it's ever re-enabled
                DungeonTrackers.Create(showTrackers: Props.showTrackers && State.showBuildingAndDungeonTrackers),
                TeleportTracker.Create(show: Props.showTrackers),
                DeployablesTrackers.Create(showTrackers: Props.showTrackers && State.showDeployableTrackers),
                PlaceablesTrackers.Create(showTrackers: Props.showTrackers && State.showPlaceableTrackers),
                BuildingTrackers.Create(showTrackers: Props.showTrackers && State.showBuildingAndDungeonTrackers),
                WatchtowerTrackers.Create(showTrackers: Props.showTrackers && State.showWatchtowerTrackers),
                TravelerTrackers.Create(showTrackers: Props.showTrackers && State.showTravelerTrackers),
                WispTracker.Create(show: Props.showTrackers),
                EnemyTrackers.Create(showTrackers: Props.showTrackers),
                PlayerTrackers.Create(showTrackers: Props.showTrackers, rotation: Props.rotation),
                QuestTrackers.Create(showTrackers: Props.showTrackers),
                DestinationTracker.Create(show: Props.showTrackers),
                ShopTracker.Create(show: Props.showTrackers),
                CompendiumTrackers.Create(showTrackers: Props.showTrackers),
                CoordinatesTrackers.Create(showTrackers: Props.showTrackers)
            });
    }

    [RishValueType]
    public struct TrackersProps
    {
        public int? rotation;
        public bool showTrackers;

        public bool minimap => rotation.HasValue;
    }

    [RishValueType]
    public struct TrackersState
    {
        public bool showWatchtowerTrackers;
        public bool showClaimTrackers;
        public bool showBuildingAndDungeonTrackers;
        public bool showPlaceableTrackers;
        public bool showDeployableTrackers;
        public bool showTravelerTrackers;

        [Default]
        private static TrackersState Default => new()
        {
            showClaimTrackers = UserPrefs.ShowClaimTrackers,
            showBuildingAndDungeonTrackers = UserPrefs.ShowBuildingAndDungeonTrackers,
            showPlaceableTrackers = UserPrefs.ShowPlaceableTrackers,
            showDeployableTrackers = UserPrefs.ShowDeployableTrackers,
            showTravelerTrackers = UserPrefs.ShowTravelerTrackers,
            showWatchtowerTrackers = UserPrefs.ShowWatchtowerTrackers,
        };
    }

}