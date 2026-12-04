// using System;
// using System.Collections.Generic;
// using BitCraft.Spacetime;
// using RishUI;
// using Roots;
// using Sappy;
// using Unity.Collections;
//
// namespace BitCraft.UI.Randy.WorldSpace
// {
//     public partial class RuinTrackers : RishElement<RuinTrackersProps>, IMountingListener, IPropsListener
//     {
//         private static event Action OnUpdate;
//
//         private static List<int> MissingEntityIdIndices { get; } = new();
//         private static List<(ulong, SmallHexTile)> Ruins { get; } = new();
//
//         void IMountingListener.ElementDidMount()
//         {
//             OnUpdate += Dirty;
//         }
//         void IMountingListener.ElementWillUnmount()
//         {
//             OnUpdate -= Dirty;
//
//             if (!Props.master) return;
//
//             MissingEntityIdIndices.Clear();
//             Ruins.Clear();
//
//             OnUpdate?.Invoke();
//         }
//
//         void IPropsListener.PropsDidChange()
//         {
//             if (!Props.master) return;
//
//             SpacetimeService.conn.Db.KnowledgeRuinsState.OnUpdate += KnowledgeRuinsState_OnUpdate;
//             SpacetimeService.conn.Db.BuildingState.OnInsert += BuildingState_OnInsert;
//
//             Setup(KnowledgeRuinsState.Get(Player.LocalEntityId));
//         }
//         void IPropsListener.PropsWillChange()
//         {
//             if (!Props.master) return;
//
//             SpacetimeService.conn.Db.KnowledgeRuinsState.OnUpdate -= KnowledgeRuinsState_OnUpdate;
//             SpacetimeService.conn.Db.BuildingState.OnInsert -= BuildingState_OnInsert;
//         }
//
//         protected override Element Render()
//         {
//             var children = new Children();
//             foreach (var (entityId, hexTile) in Ruins)
//             {
//                 children.Add(Tracker.Create(
//                     key: entityId,
//                     entityId: entityId,
//                     show: Props.showTrackers,
//                     hexTile: hexTile,
//                     onCustomTrack: Sappy.CustomTrack));
//             }
//
//             return Div.Create(className: "absolute-fill", children: children);
//         }
//
//         // TODO: All of this won't be necessary once we add entity id to KnowledgeLocationEntry
//         [SapTarget]
//         private static async void CustomTrack(SmallHexTile hexTile)
//         {
//             var coordinates = hexTile.ToOffsetCoordinates();
//             var results = await SpacetimeService.conn.Db.LocationState.RemoteQuery($"WHERE x = {coordinates.X} AND z = {coordinates.Z}");
//             if (results.Length <= 0) return;
//             var entityId = results[0].EntityId;
//             UpdateEntityId(hexTile, entityId);
//
//             TrackingState.Track(entityId);
//         }
//
//         private static void KnowledgeRuinsState_OnUpdate(EventContext dbEvent, KnowledgeRuinsState oldValue, KnowledgeRuinsState newValue)
//         {
//             if (newValue.EntityId != Player.LocalEntityId) return;
//
//             Setup(newValue);
//         }
//
//         private static void BuildingState_OnInsert(EventContext dbEvent, BuildingState insertedValue)
//         {
//             var loc = dbEvent.Db.LocationState.EntityId.Find(insertedValue.EntityId);
//             UpdateEntityId(loc.SmallHexTileCoordinates, insertedValue.EntityId);
//         }
//
//         private static void Setup(KnowledgeRuinsState state)
//         {
//             foreach (var entry in state.Entries)
//             {
//                 // if (entry.State != KnowledgeState.Acquired) continue;
//                 // TODO: We should add entity id to KnowledgeLocationEntry
//                 var coordinates = entry.Location.Coordinates;
//                 var entityId = BuildingState.GetBuildingEntityId(coordinates);
//                 Add(entityId, coordinates);
//             }
//
//             OnUpdate?.Invoke();
//         }
//
//         private static void Add(ulong entityId, SmallHexTile hexTile)
//         {
//             if (entityId <= 0)
//             {
//                 MissingEntityIdIndices.Add(Ruins.Count);
//             }
//             Ruins.Add((entityId, hexTile));
//         }
//
//         private static void UpdateEntityId(SmallHexTile hexTile, ulong entityId)
//         {
//             // TODO: Only go over ruins without entity id
//             for (var i = MissingEntityIdIndices.Count - 1; i >= 0; i--)
//             {
//                 var index = MissingEntityIdIndices[i];
//
//                 var otherHexTile = Ruins[index].Item2;
//                 if (otherHexTile != hexTile) continue;
//
//                 UpdateEntityId(index, entityId);
//                 MissingEntityIdIndices.RemoveSwapBack(i);
//                 OnUpdate?.Invoke();
//                 return;
//             }
//         }
//         private static void UpdateEntityId(int index, ulong entityId)
//         {
//             Ruins[index] = new ValueTuple<ulong, SmallHexTile>(entityId, Ruins[index].Item2);
//         }
//     }
//
//     [RishValueType]
//     public struct RuinTrackersProps
//     {
//         public bool master;
//         public bool showTrackers;
//     }
// }