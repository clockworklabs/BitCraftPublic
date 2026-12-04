using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class Mutes : RishElement<NoProps, MutesState>, IMountingListener
        {
            private Dictionary<ulong, MutedItemProps> CachedData { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.BlockedPlayerState.OnInsert += BlockedPlayerState_OnInsert;
                SpacetimeService.global.Db.BlockedPlayerState.OnDelete += BlockedPlayerState_OnDelete;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;

                InitialSetup();
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.BlockedPlayerState.OnInsert -= BlockedPlayerState_OnInsert;
                SpacetimeService.global.Db.BlockedPlayerState.OnDelete -= BlockedPlayerState_OnDelete;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;

                CachedData.Clear();
            }

            protected override Element Render()
            {
                if (State.mutes.Count <= 0)
                {
                    return Empty.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "p-3"
                        },
                        text: "Muted players will be shown here. To mute a player, type \"/mute\" followed by the player name in chat or select \"Mute\" in the context menu when right-clicking a player name in chat, player portrait, or player character.");
                }

                var children = new Children();
                foreach (var props in State.mutes)
                {
                    if (State.search.IsEmpty || props.username.Contains(State.search, StringComparison.OrdinalIgnoreCase))
                    {
                        children.Add(MutedItem.Create(key: props.entityId, props: props));
                    }
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        SearchBar.Create(value: State.search, placeholder: "Search muted players", onChange: SetSearch),
                        children.Count > 0
                            ? VScrollView.Create(className: "flex-grow-1", children: children)
                            : Empty.Create(className: "flex-grow-1", text: "No players found.")
                    });
            }

            private void InitialSetup()
            {
                foreach (var state in SpacetimeService.global.Db.BlockedPlayerState.OwnerEntityId.Filter(Player.LocalEntityId))
                {
                    Add(state.BlockedEntityId);
                }
            }

            private void BlockedPlayerState_OnInsert(Global.EventContext context, Global.BlockedPlayerState row)
            {
                if (row.OwnerEntityId != Player.LocalEntityId) return;
                Add(row.BlockedEntityId);
            }
            private void BlockedPlayerState_OnDelete(Global.EventContext context, Global.BlockedPlayerState row)
            {
                if (row.OwnerEntityId != Player.LocalEntityId) return;
                var entityId = row.BlockedEntityId;
                Remove(entityId);
                CachedData.Remove(entityId);
            }

            private void PlayerUsernameState_OnUpdate(EventContext context, PlayerUsernameState oldRow, PlayerUsernameState newRow)
            {
                var entityId = newRow.EntityId;
                if (!CachedData.TryGetValue(entityId, out var data)) return;
                data.username = newRow.Username;
                CachedData[entityId] = data;

                RefreshData(data);
            }

            private async void Add(ulong entityId)
            {
                var props = await GetData(entityId);
                using (ManagedContext.New())
                {
                    SetAndSortMutes(new RishList<MutedItemProps> { State.mutes, props });
                }
            }
            private void Remove(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var result = new RishList<MutedItemProps>();
                    foreach (var item in State.mutes)
                    {
                        if (item.entityId == entityId) continue;
                        result.Add(item);
                    }

                    if (result.Count == State.mutes.Count) return;

                    SetMutes(result);
                }
            }

            [RequiresManagedContext]
            private void SetAndSortMutes(RishList<MutedItemProps> items)
            {
                items.Sort();

                SetMutes(items);
            }

            private void RefreshData(MutedItemProps newData)
            {
                using (ManagedContext.New())
                {
                    var entityId = newData.entityId;
                    var regulars = new RishList<MutedItemProps>();
                    foreach (var props in State.mutes)
                    {
                        regulars.Add(props.entityId == entityId ? newData : props);
                    }

                    SetMutes(regulars);
                }
            }

            private void SetSearch(string v) => SetSearch((RishString)v);

            private async Task<MutedItemProps> GetData(ulong entityId)
            {
                if (!CachedData.TryGetValue(entityId, out var data))
                {
                    string username;
                    if (PlayerUsernameState.TryGet(entityId, out var usernameState))
                    {
                        username = usernameState.Username;
                    }
                    else
                    {
                        var playerUsernameResults = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {entityId}");
                        username = playerUsernameResults.Length > 0 ? playerUsernameResults[0].Username : "Unknown user";
                    }
                    data = new MutedItemProps
                    {
                        entityId = entityId,
                        username = username
                    };

                    CachedData.Add(entityId, data);
                }

                return data;
            }
        }

        [RishValueType]
        public struct MutesState
        {
            public RishString search;
            public RishList<MutedItemProps> mutes;
        }
    }
}