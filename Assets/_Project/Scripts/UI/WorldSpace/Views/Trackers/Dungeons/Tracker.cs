using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DungeonTrackers
    {
        public partial class Tracker : RishElement<DungeonTrackerProps, DungeonTrackerState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<int> Countdown;

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                Countdown.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(BuildingState.Get(Props.entityId));
                SetupSecondsLeft();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Props.show
                ? IconTracker.Create(
                    layer: 3,
                    trackingEntityId: Props.entityId,
                    hexTile: Props.hexTile,
                    hideInUnexplored: true,
                    icon: Props.isCollapsed ? BasicIcons.RuinsClosed : BasicIcons.RuinsOpen,
                    miniIcon: Props.isCollapsed ? BasicIcons.RuinsClosed : BasicIcons.RuinsOpen,
                    detailedMapZoom: MapZoom.Map,
                    normalColor: Props.isOccupied ? "yellow" : default,
                    hoveredColor: Props.isOccupied ? "mustard" : default,
                    pressedColor: Props.isOccupied ? "mud" : default,
                    miniMapZoom: MapZoom.Minimap,
                    title: State.name,
                    subtitle: $"{{0}}{{1}}|~{(State.tier.HasValue ? $"Tier {{0}}|~{State.tier.Value}" : string.Empty)}|~{(Props.isCollapsed ? $"\n{{0}} until respawn|~{TimeFormat.Numeric(State.secondsLeft)}" : null)}")
                : Element.Null;

            [SapTarget]
            private int GetSecondsLeft() => State.secondsLeft;

            private void Setup(BuildingState buildingState)
            {
                var buildingDesc = BuildingDesc.Get(buildingState?.BuildingDescriptionId ?? 0);

                SetName(buildingDesc?.Name ?? "Dungeon");
                SetTier(buildingDesc?.Level);
            }

            private void SetupSecondsLeft()
            {
                if (Props.respawnTimestamp == 0 || !Props.isCollapsed)
                {
                    SetSecondsLeft(0);
                    return;
                }

                var secondsLeft = (int)(((long)Props.respawnTimestamp - ServerTime.CurrentTime) / 1000);
                SetSecondsLeft(secondsLeft);

                if (secondsLeft <= 0) return;

                Countdown.Stop();
                Countdown = DoMotion.Tween(Sappy.GetSecondsLeft.Callback, SappyState.SetSecondsLeft, 0, secondsLeft, Ease.Linear);
            }
        }

        [RishValueType]
        public struct DungeonTrackerProps
        {
            public ulong entityId;
            public SmallHexTile hexTile;
            public ulong respawnTimestamp;
            public bool show;
            public bool isCollapsed;
            public bool isOccupied;
        }

        [RishValueType]
        public struct DungeonTrackerState
        {
            public RishString name;
            public int? tier;
            public int secondsLeft;
        }
    }
}