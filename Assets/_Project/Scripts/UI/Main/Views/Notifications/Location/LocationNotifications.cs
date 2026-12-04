using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class LocationNotifications : RishElement<LocationNotificationsProps>, IMountingListener
    {
        private const int EmpireCooldownSeconds = 10; // TODO: Move to static data params
        private const int SettlementExitRadius = 9; // TODO: Move to static data params

        private static bool AlreadySignedIn { get; set; }

        private SmallHexTile _currentLocation;
        private SmallHexTile CurrentLocation
        {
            get => _currentLocation;
            set
            {
                if (_currentLocation == value) return;

                PrevLocation = _currentLocation;
                _currentLocation = value;

                if (PrevLocation.ParentLargeTile != value.ParentLargeTile)
                {
                    CurrentChunkIndex = TerrainChunkState.CalculateChunkIndex(value.ChunkCoordinates);
                }

                CurrentSettlementEntityId = ClaimTileState.TryGetClaimOnTile(value);
            }
        }
        private SmallHexTile PrevLocation { get; set; }
        private ulong _currentChunkIndex;
        private ulong CurrentChunkIndex
        {
            get => _currentChunkIndex;
            set
            {
                if (_currentChunkIndex == value) return;

                _currentChunkIndex = value;

                var empireChunk = Global.EmpireChunkState.GetByChunkIndex(value);
                var empireEntityId = empireChunk?.EmpireEntityId ?? 0;

                ContestedChunkIndex = 0;
                CurrentEmpireEntityId = empireEntityId;
            }
        }

        private ulong _contestedChunkIndex;
        private ulong ContestedChunkIndex
        {
            get => _contestedChunkIndex;
            set
            {
                if ((_contestedChunkIndex == 0) == (value == 0)) return;

                var now = DateTime.UtcNow;
                if (_contestedChunkIndex == 0)
                {
                    _contestedChunkIndex = _currentChunkIndex;
                    var lastTime = EmpireExitTimes.GetValueOrDefault(_contestedChunkIndex, DateTime.MinValue);
                    if ((now - lastTime).TotalSeconds > EmpireCooldownSeconds)
                    {
                        Enqueue(NotificationType.Contested, 0, false);
                    }
                }
                else
                {
                    var lastTime = EmpireExitTimes.GetValueOrDefault(_contestedChunkIndex, DateTime.MinValue);
                    if ((now - lastTime).TotalSeconds > EmpireCooldownSeconds)
                    {
                        Enqueue(NotificationType.Contested, _contestedChunkIndex, true);
                    }
                    EmpireExitTimes[_contestedChunkIndex] = now;
                    _contestedChunkIndex = 0;
                }
            }
        }


        private ulong _currentEmpireEntityId;
        private ulong CurrentEmpireEntityId
        {
            get => _currentEmpireEntityId;
            set
            {
                if (_currentEmpireEntityId == value) return;

                var now = DateTime.UtcNow;
                if (value == 0)
                {
                    var lastTime = EmpireExitTimes.GetValueOrDefault(_currentEmpireEntityId, DateTime.MinValue);
                    if ((now - lastTime).TotalSeconds > EmpireCooldownSeconds)
                    {
                        Enqueue(NotificationType.Empire, _currentEmpireEntityId, true);
                    }

                    EmpireExitTimes[_currentEmpireEntityId] = now;
                }
                else
                {
                    var lastTime = EmpireExitTimes.GetValueOrDefault(value, DateTime.MinValue);
                    if ((now - lastTime).TotalSeconds > EmpireCooldownSeconds)
                    {
                        Enqueue(NotificationType.Empire, value, false);
                    }
                }

                _currentEmpireEntityId = value;
            }
        }
        private int OutsideOfClaimCount { get; set; }
        private bool InValidSettlement { get; set; }
        private ulong _currentSettlementEntityId;
        private ulong CurrentSettlementEntityId
        {
            get => _currentSettlementEntityId;
            set
            {
                if (_currentSettlementEntityId == value)
                {
                    OutsideOfClaimCount = 0;
                    return;
                }

                if (value == 0 && InValidSettlement)
                {
                    if (OutsideOfClaimCount > SettlementExitRadius)
                    {
                        var radiusCells = SmallHexTile.CoordinatesInRadius(CurrentLocation, SettlementExitRadius);
                        foreach (var otherCell in radiusCells)
                        {
                            if (otherCell == CurrentLocation) continue;
                            var otherClaimEntityId = ClaimTileState.TryGetClaimOnTile(otherCell);
                            if (otherClaimEntityId == _currentSettlementEntityId)
                            {
                                return;
                            }
                        }
                    }
                    else
                    {
                        OutsideOfClaimCount++;
                        return;
                    }

                    Enqueue(NotificationType.Settlement, _currentSettlementEntityId, true);
                }
                else
                {
                    InValidSettlement = ClaimLocalState.TryGet(value, out var description) &&
                                        BuildingDesc.TryGet(description.BuildingDescriptionId, out var buildingDesc) &&
                                        buildingDesc.HasCategory(BuildingCategory.Residential);

                    if (InValidSettlement)
                    {
                        Enqueue(NotificationType.Settlement, value, false);
                    }
                }

                _currentSettlementEntityId = value;
            }
        }

        private Dictionary<ulong, DateTime> EmpireExitTimes { get; } = new();

        private List<NotificationData> Queue { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            Player.Local.PlayerMoved.Add(Sappy.UpdateCurrentLocation);
            UpdateCurrentLocation();
        }
        void IMountingListener.ElementWillUnmount()
        {
            Player.Local.PlayerMoved.Remove(Sappy.UpdateCurrentLocation);
        }

        protected override Element Render()
        {
            if (!Props.visible || Queue.Count <= 0) return Element.Null;

            var data = Queue[0];

            return data.type switch
            {
                NotificationType.Empire => EmpireNotification.Create(
                    key: data.isLeaving ? 0 : data.entityId,
                    entityId: data.entityId,
                    isLeaving: data.isLeaving),
                NotificationType.Contested => ContestedNotification.Create(
                    key: data.entityId,
                    isLeaving: data.isLeaving),
                NotificationType.Settlement => SettlementNotification.Create(
                    key: data.isLeaving ? 0 : data.entityId,
                    entityId: data.entityId,
                    isLeaving: data.isLeaving),
            };
        }

        [SapTarget]
        private void UpdateCurrentLocation()
        {
            var coordinates = Player.Local.LocalFloatCoordinates;
            if (coordinates.Dimension != Dimensions.OVERWORLD) return;
            CurrentLocation = coordinates.ParentSmallTile;

            AlreadySignedIn = true;
        }

        private void Enqueue(NotificationType type, ulong entityId, bool isLeaving) => Enqueue(new NotificationData
        {
            type = type,
            entityId = entityId,
            isLeaving = isLeaving
        });
        private void Enqueue(NotificationData data)
        {
            if (!AlreadySignedIn || (data.isLeaving && CurrentLocation.DistanceTo(PrevLocation) > 3)) return;

            var index = Queue.Count;
            for (var i = index - 1; i >= 1; i--)
            {
                var enqueued = Queue[i];
                if (enqueued.type == data.type)
                {
                    Queue.RemoveAt(i);
                    index = i;
                }
                else if (data.type == NotificationType.Empire || data.type == NotificationType.Contested)
                {
                    index = i;
                }
            }

            Queue.Insert(index, data);

            Dirty();
        }

        private void Dequeue()
        {
            if (Queue.Count <= 0) return;

            Queue.RemoveAt(0);

            Dirty();
        }

        private enum NotificationType { Empire, Settlement, Contested }
        private struct NotificationData
        {
            public NotificationType type;
            public bool isLeaving;
            public ulong entityId;
        }
    }

    [RishValueType]
    public struct LocationNotificationsProps
    {
        public bool visible;
    }

    [RishValueType]
    public struct LocationNotificationsState
    {
        public int chunkIndex;
        public ulong empireEntityId;
        public ulong settlementEntityId;
    }
}