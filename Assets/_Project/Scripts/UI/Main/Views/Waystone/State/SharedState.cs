using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class WaystoneModal
    {
        private static class SharedState
        {
            public static event Action OnDirty;

            private static List<WaystoneState> Entries { get; } = new();
            private static ReadOnlyCollection<WaystoneState> _readOnlyEntries;
            private static ReadOnlyCollection<WaystoneState> ReadOnlyEntries => _readOnlyEntries ??= Entries.AsReadOnly();

            private static Dictionary<ulong, BuildingState> BuildingStates { get; } = new();
            private static Dictionary<ulong, LocationState> LocationStates { get; } = new();
            private static Dictionary<ulong, Global.ClaimState> ClaimStates { get; } = new();

            private static Dictionary<ulong, WaystoneState> WaystonesDictionary { get; } = new();
            private static Stack<WaystoneState> WaystonesPool { get; } = new();

            public static BuildingState GetBuildingState(ulong entityId) => BuildingStates.GetValueOrDefault(entityId);
            public static LocationState GetLocationState(ulong entityId) => LocationStates.GetValueOrDefault(entityId);
            public static Global.ClaimState GetClaimState(ulong entityId) => ClaimStates.GetValueOrDefault(entityId);

            public static WaystoneState CreateWaystone(WaystoneEntryData data)
            {
                if (!WaystonesPool.TryPop(out var waystone))
                {
                    waystone = new WaystoneState();
                }
                waystone.Create(data);
                WaystonesDictionary.Add(data.entityId, waystone);

                return waystone;
            }
            public static void ResetWaystone(ulong entityId)
            {
                if (WaystonesDictionary.TryGetValue(entityId, out var waystone))
                {
                    WaystonesPool.Push(waystone);
                    WaystonesDictionary.Remove(entityId);
                }
            }

            // public static GroupState GetWaystoneGroup(int buildingId) => WaystoneGroupsDictionary[buildingId];
            public static WaystoneState GetWaystone(ulong entityId) => WaystonesDictionary[entityId];

            public static void Setup(BuildingState[] buildings, LocationState[] locations, Global.ClaimState[] claimDescriptions, RishList<WaystoneEntryData> entries, FilterData filter)
            {
                Reset();

                foreach (var state in buildings)
                {
                    BuildingStates.TryAdd(state.EntityId, state);
                }
                foreach (var state in locations)
                {
                    LocationStates.TryAdd(state.EntityId, state);
                }
                foreach (var state in claimDescriptions)
                {
                    ClaimStates.TryAdd(state.EntityId, state);
                }

                foreach (var data in entries)
                {
                    var waystoneGroup = CreateWaystone(data);
                    Entries.Add(waystoneGroup);

                    waystoneGroup.Filter(filter);
                }

                OnDirty?.Invoke();
            }

            public static void Reset()
            {
                foreach (var waystone in Entries)
                {
                    waystone.Reset();
                }
                Entries.Clear();

                BuildingStates.Clear();
                LocationStates.Clear();
                ClaimStates.Clear();
            }

            public static void Filter(FilterData filter)
            {
                var dirty = false;
                foreach (var waystone in Entries)
                {
                    dirty |= waystone.Filter(filter);
                }

                if (dirty)
                {
                    OnDirty?.Invoke();
                }
            }

            public static bool IsVisible()
            {
                foreach (var waystoneGroup in Entries)
                {
                    if (waystoneGroup.Visible) return true;
                }

                return false;
            }

            public static ReadOnlyCollection<WaystoneState> GetAllWaystones() => ReadOnlyEntries;
        }
    }
}