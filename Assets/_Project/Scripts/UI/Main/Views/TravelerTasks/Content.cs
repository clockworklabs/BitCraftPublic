using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener, IPropsListener<ContentProps>
        {
            private const int MinDistanceRequired = 7; //Note: same as TravelerEntity.MAX_DISTANCE_TO_TALK

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TravelerTaskState.OnInsert += OnTravelerTaskInsert;
                SpacetimeService.conn.Db.TravelerTaskState.OnDelete += OnTravelerTaskDelete;
                SpacetimeService.conn.Db.TravelerTaskState.OnUpdate += OnTravelerTaskUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += OnMobileEntityUpdate;
                SpacetimeService.conn.Db.TravelerTaskCreditState.OnUpdate += OnTravelerTaskCreditUpdate;
                Player.Local.PlayerMoved.Add(Sappy.OnPlayerMoved);
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TravelerTaskState.OnInsert -= OnTravelerTaskInsert;
                SpacetimeService.conn.Db.TravelerTaskState.OnDelete -= OnTravelerTaskDelete;
                SpacetimeService.conn.Db.TravelerTaskState.OnUpdate -= OnTravelerTaskUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= OnMobileEntityUpdate;
                SpacetimeService.conn.Db.TravelerTaskCreditState.OnUpdate -= OnTravelerTaskCreditUpdate;
                Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMoved);
            }

            void IPropsListener<ContentProps>.PropsDidChange(ContentProps? prev)
            {
                if (!prev.HasValue)
                {
                    Setup(MobileEntityState.Get(Player.LocalEntityId));
                }

                if (Props.initialTravelerType != State.travelerType)
                {
                    SetTravelerType(Props.initialTravelerType);
                }
            }

            void IPropsListener<ContentProps>.PropsWillChange() { }

            protected override Element Render() => State.travelerType == NpcType.None
                ? TravelerSelect.Create(selectedAction: SetTravelerType)
                : VStack.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "overflow-hidden"
                    },
                    gap: 4,
                    children: new Children
                    {
                        Heading.Create(
                            credits: State.credits,
                            back: Sappy.OnBack),
                        TravelerInfo.Create(travelerType: State.travelerType, closestTravelerEntityId: State.travelerEntityId, onTraveler: SetTravelerType),
                        Tasks.Create(tasks: State.tasks, travelerEntityId: State.travelerEntityId, withinTravelerProximity: State.withinTravelerProximity, credits: State.credits, overlayAction: Props.overlayAction)
                    });

            private void OnTravelerTaskInsert(EventContext ctx, TravelerTaskState insertedValue)
            {
                if (insertedValue.PlayerEntityId != Player.LocalEntityId ||
                    insertedValue.TravelerId != (int)State.travelerType) return;

                AddTask(insertedValue.EntityId);
                if (insertedValue.Completed)
                {
                    SetCompletedTasksCount(State.completedTasksCount + 1);
                }
            }

            private void OnTravelerTaskDelete(EventContext ctx, TravelerTaskState deletedValue)
            {
                if (deletedValue.PlayerEntityId != Player.LocalEntityId ||
                    deletedValue.TravelerId != (int)State.travelerType) return;

                RemoveTask(deletedValue.EntityId);
                if (deletedValue.Completed)
                {
                    SetCompletedTasksCount(State.completedTasksCount - 1);
                }
            }

            private void OnTravelerTaskUpdate(EventContext ctx, TravelerTaskState oldValue, TravelerTaskState newValue)
            {
                if (newValue.Completed == oldValue.Completed || !newValue.Completed || newValue.PlayerEntityId != Player.LocalEntityId || newValue.TravelerId != (int)State.travelerType) return;

                SetCompletedTasksCount(State.completedTasksCount + 1);
            }

            private void OnMobileEntityUpdate(EventContext ctx, MobileEntityState oldValue, MobileEntityState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    Setup(newValue);
                }
                else if (newValue.EntityId == State.travelerEntityId)
                {
                    SetupNearestTraveler();
                }
            }

            private void OnTravelerTaskCreditUpdate(EventContext context, TravelerTaskCreditState oldRow, TravelerTaskCreditState newRow)
            {
                if (newRow.PlayerEntityId == Player.LocalEntityId && newRow.TravelerId == (int)State.travelerType)
                {
                    SetCredits(newRow.Credits);
                }
            }

            [SapTarget]
            private void OnPlayerMoved()
            {
                var floatHexTile = Player.Local.LocalFloatCoordinates;
                var dimension = floatHexTile.Dimension;
                SetPlayerDimension(dimension);
                SetPlayerTile(floatHexTile);

                SetupNearestTraveler();
            }

            private void AddTask(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    SetTasks(new RishList<ulong>
                    {
                        State.tasks,
                        entityId
                    });
                }
            }

            private void RemoveTask(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var tasks = new RishList<ulong>();
                    foreach (var task in State.tasks)
                    {
                        if (task == entityId) continue;
                        tasks.Add(task);
                    }

                    SetTasks(tasks);
                }
            }

            private void SetTravelerType(NpcType value)
            {
                RishSetTravelerType(value);

                SetTasks(RishList<ulong>.Null);
                var completedCount = 0;
                var tasks = SpacetimeService.conn.Db.TravelerTaskState.PerPlayerAndTravelerId.Filter((Player.LocalEntityId, (int)value)).ToArray();
                foreach (var task in tasks)
                {
                    AddTask(task.EntityId);
                    if (task.Completed)
                    {
                        completedCount++;
                    }
                }

                SetCompletedTasksCount(completedCount);

                SetupNearestTraveler();
                SetCredits(SpacetimeService.conn.Db.TravelerTaskCreditState.PlayerAndTravelerId.Filter((Player.LocalEntityId, (int)value)).FirstOrDefault()?.Credits ?? 0);
            }

            private void Setup(MobileEntityState state)
            {
                uint? dimension;
                FloatHexTile floatHexTile;
                bool dirty;
                if (state != null)
                {
                    var location = state.Location;
                    dimension = location.Dimension;
                    floatHexTile = Player.Local.LocalFloatCoordinates;

                    dirty = dimension != State.playerDimension || floatHexTile != State.playerTile;
                }
                else
                {
                    dimension = null;
                    floatHexTile = default;
                    dirty = true;
                }

                SetPlayerDimension(dimension);
                SetPlayerTile(floatHexTile);

                if (dirty)
                {
                    SetupNearestTraveler();
                }
            }

            private void SetupNearestTraveler()
            {
                var travelerType = State.travelerType;
                if (!State.playerDimension.HasValue || !NpcDesc.TryGet(travelerType, out _))
                {
                    SetTravelerEntityId(0);
                    SetWithinTravelerProximity(false);
                    return;
                }

                var playerDimension = State.playerDimension.Value;
                var playerTile = State.playerTile;

                ulong entityId = 0;
                var shortestDistance = float.MaxValue;
                var nearestTile = new FloatHexTile();

                foreach (var traveler in SpacetimeService.conn.Db.NpcState.Iter())
                {
                    if (traveler.NpcType != travelerType || !MobileEntityState.TryGet(traveler.EntityId, out var mobileEntity) || mobileEntity.Dimension != playerDimension) continue;

                    var travelerTile = mobileEntity.Location;
                    var distanceToTraveler = playerTile.DistanceTo(travelerTile);
                    if (distanceToTraveler >= shortestDistance) continue;

                    entityId = traveler.EntityId;
                    shortestDistance = distanceToTraveler;
                    nearestTile = travelerTile;
                }

                SetTravelerEntityId(entityId);
                SetTravelerTile(nearestTile);
                SetWithinTravelerProximity(entityId > 0 && shortestDistance <= MinDistanceRequired);
            }

            [SapTarget]
            private void OnBack() => SetTravelerType(NpcType.None);
        }

        [RishValueType]
        public struct ContentProps
        {
            public NpcType initialTravelerType;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;
        }

        [RishValueType]
        public struct ContentState
        {
            public NpcType travelerType;
            public RishList<ulong> tasks;
            public int completedTasksCount;
            public ulong travelerEntityId;

            [IgnoreComparison]
            public FloatHexTile travelerTile;

            [IgnoreComparison]
            public uint? playerDimension;

            [IgnoreComparison]
            public FloatHexTile playerTile;

            public bool withinTravelerProximity;
            public uint credits;
        }
    }
}