using BitCraft.Global;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class RegionTravelEventNotification : RishElement<RegionTravelEventNotificationProps, RegionTravelEventNotificationState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            RegionTravelState.OnPreparation += SetPreparingToTravel;
            RegionTravelState.OnNewTarget += SetupTarget;

            SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate += OnRegionPopulationUpdate;
            SpacetimeService.global.Db.WorldRegionNameState.OnUpdate += OnWorldRegionNameUpdate;

            SetupTarget(RegionTravelState.Direction, RegionTravelState.TargetIndex);
        }
        void IMountingListener.ElementWillUnmount()
        {
            RegionTravelState.OnPreparation -= SetPreparingToTravel;
            RegionTravelState.OnNewTarget -= SetupTarget;

            SpacetimeService.global.Db.RegionPopulationInfo.OnUpdate -= OnRegionPopulationUpdate;
            SpacetimeService.global.Db.WorldRegionNameState.OnUpdate -= OnWorldRegionNameUpdate;
        }

        protected override Element Render()
        {
            if (!Props.visible || State.travelDirection == RegionTravelState.TravelDirection.None) return Element.Null;

            const string sandColor = "#D5BB72";

            var keybindingIcons = InputActionUtils.GetIconDisplayString(HotkeysActions.BasicControls.RegionTeleport);
            var targetText = State.targetName.IsEmpty
                ? string.Empty
                : $" to <{{0}}>{{1}} (R{{2}})</color>|~{sandColor}|~{State.targetName}|~{State.targetIndex}";

            return AbstractEventNotification.Create(
                icon: SimplifiedIcons.Boat,
                children: new Children
                {
                    H4.Create(
                        enableRichText: true,
                        text: State.preparingToTravel
                            ? $"Preparing to travel{{0}}|~{targetText}"
                            : $"Travel {{0}}{{1}}|~{GetTravelDirection(State.travelDirection)}|~{targetText}"),
                    State.preparingToTravel
                        ? Countdown.Create()
                        : H6.Create(text: $"<{{0}}>{{1}}</color> Online Players|~{sandColor}|~{State.targetOnlinePlayers}", enableRichText: true),
                    P.Create(
                        className: "text-sand",
                        enableRichText: true,
                        text:  State.preparingToTravel
                            ? $"Press <style=icon>{{0}}</style> to cancel|~{BasicIcons.KeyEsc}"
                            : State.targetQueueSize > 0
                                ? $"Press {{0}} to join the queue (you will immediately leave this region)|~{keybindingIcons}"
                                : $"Press {{0}} to travel|~{keybindingIcons}"),
                    State.targetQueueSize > 0
                        ? BadgeLabel.Create(
                            badge: new SmallBadgeProps
                            {
                                icon = BasicIcons.Exclaim,
                                color = SmallBadge.Color.Yellow
                            },
                            label: $"{{0}} players in queue|~{State.targetQueueSize}",
                            backgroundFill: true)
                        : Element.Null
                });
        }

        private void SetupTarget(RegionTravelState.TravelDirection direction, byte targetIndex)
        {
            SetTravelDirection(direction);

            if (direction != RegionTravelState.TravelDirection.None)
            {
                SetTargetIndex(targetIndex);
                Setup(SpacetimeService.global.Db.RegionPopulationInfo.RegionId.Find(targetIndex));
                Setup(SpacetimeService.global.Db.WorldRegionNameState.Id.Find(targetIndex));
            }
            else
            {
                SetTargetIndex(null);
            }
        }

        private void OnRegionPopulationUpdate(EventContext ctx, RegionPopulationInfo oldValue, RegionPopulationInfo newValue)
        {
            if (newValue.RegionId != State.targetIndex) return;

            Setup(newValue);
        }

        private void OnWorldRegionNameUpdate(EventContext ctx, WorldRegionNameState oldValue, WorldRegionNameState newValue)
        {
            if (newValue.Id != State.targetIndex) return;

            Setup(newValue);
        }

        private void Setup(RegionPopulationInfo info)
        {
            SetTargetOnlinePlayers(info?.SignedInPlayers ?? 0);
            SetTargetQueueSize(info?.PlayersInQueue ?? 0);
        }
        private void Setup(WorldRegionNameState state) => SetTargetName(state?.PlayerFacingName);

        private static string GetTravelDirection(RegionTravelState.TravelDirection travelDirection) => travelDirection switch
        {
            RegionTravelState.TravelDirection.North => "North",
            RegionTravelState.TravelDirection.NorthEast => "North East",
            RegionTravelState.TravelDirection.East => "East",
            RegionTravelState.TravelDirection.SouthEast => "South East",
            RegionTravelState.TravelDirection.South => "South",
            RegionTravelState.TravelDirection.SouthWest => "South West",
            RegionTravelState.TravelDirection.West => "West",
            RegionTravelState.TravelDirection.NorthWest => "North West"
        };
    }

    [RishValueType]
    public struct RegionTravelEventNotificationProps
    {
        public bool visible;
    }

    [RishValueType]
    public struct RegionTravelEventNotificationState
    {
        public RegionTravelState.TravelDirection travelDirection;
        public RishString targetName;
        public byte? targetIndex;
        public uint targetOnlinePlayers;
        public uint targetQueueSize;
        public bool preparingToTravel;

        [Default]
        private static RegionTravelEventNotificationState Default => new() { preparingToTravel = RegionTravelState.PreparingToTravel };
    }
}