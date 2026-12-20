using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class FriendsList : RishElement<FriendsListProps, FriendsListState>, IMountingListener
        {
            private Dictionary<ulong, FriendData> CachedData { get; } = new();

            private static Dictionary<ulong, Identity> IdentityByEntityId { get; } = new();
            private static Dictionary<Identity, ulong> EntityIdByIdentity { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.FriendsState.OnInsert += FriendsState_OnInsert;
                SpacetimeService.global.Db.FriendsState.OnDelete += FriendsState_OnDelete;
                SpacetimeService.global.Db.FriendsState.OnUpdate += FriendsState_OnUpdate;
                SpacetimeService.global.Db.SignedInPlayerState.OnInsert += SignedInPlayerState_OnInsert;
                SpacetimeService.global.Db.SignedInPlayerState.OnDelete += SignedInPlayerState_OnDelete;
                SpacetimeService.global.Db.UserRegionState.OnUpdate += UserRegionState_OnUpdate;
                SpacetimeService.global.Db.VisibilityState.OnInsert += VisibilityState_OnInsert;
                SpacetimeService.global.Db.VisibilityState.OnUpdate += VisibilityState_OnUpdate;
                SpacetimeService.global.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
                SpacetimeService.global.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
                SpacetimeService.global.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;

                InitialSetup();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.FriendsState.OnInsert -= FriendsState_OnInsert;
                SpacetimeService.global.Db.FriendsState.OnDelete -= FriendsState_OnDelete;
                SpacetimeService.global.Db.FriendsState.OnUpdate -= FriendsState_OnUpdate;
                SpacetimeService.global.Db.SignedInPlayerState.OnInsert -= SignedInPlayerState_OnInsert;
                SpacetimeService.global.Db.SignedInPlayerState.OnDelete -= SignedInPlayerState_OnDelete;
                SpacetimeService.global.Db.UserRegionState.OnUpdate -= UserRegionState_OnUpdate;
                SpacetimeService.global.Db.VisibilityState.OnInsert -= VisibilityState_OnInsert;
                SpacetimeService.global.Db.VisibilityState.OnUpdate -= VisibilityState_OnUpdate;
                SpacetimeService.global.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
                SpacetimeService.global.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
                SpacetimeService.global.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;

                CachedData.Clear();
            }

            protected override Element Render()
            {
                Element content;
                if (State.loading)
                {
                    content = VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-center",
                            "mt-3"
                        },
                        gap: 2,
                        children: new Children
                        {
                            LoadingSpinner.Create(),
                            H5.Create(className: "text-center", text: "Loading...")
                        });
                }
                else if (State.empty)
                {
                    content = Empty.Create(className: "flex-grow-1", text: $"No friends yet. Click the <style=inline-icon>{{0}}</style> to add a friend.|~{BasicIcons.Plus}");
                }
                else
                {
                    var favorites = new Children();
                    var onlineFavoritesCount = 0;
                    foreach (var data in State.favorites)
                    {
                        if (State.search.IsEmpty || data.username.Contains(State.search, StringComparison.OrdinalIgnoreCase))
                        {
                            favorites.Add(FriendItem.Create(
                                key: data.entityId,
                                entityId: data.entityId,
                                isFavorite: true,
                                username: data.username,
                                online: data.IsVisible(State.claimEntityId),
                                regionIndex: data.regionIndex,
                                localPlayerRegionIndex: State.regionIndex,
                                onOverlay: OnOverlay));
                        }
                        if (data.online)
                        {
                            onlineFavoritesCount++;
                        }
                    }

                    var friends = new Children();
                    var onlineFriendsCount = 0;
                    foreach (var data in State.regulars)
                    {
                        if (State.search.IsEmpty || data.username.Contains(State.search, StringComparison.OrdinalIgnoreCase))
                        {
                            friends.Add(FriendItem.Create(
                                key: data.entityId,
                                entityId: data.entityId,
                                isFavorite: false,
                                username: data.username,
                                online: data.IsVisible(State.claimEntityId),
                                regionIndex: data.regionIndex,
                                localPlayerRegionIndex: State.regionIndex,
                                onOverlay: OnOverlay));
                        }
                        if (data.online)
                        {
                            onlineFriendsCount++;
                        }
                    }

                    content = favorites.Count > 0 || friends.Count > 0
                        ? VStack.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            children: new Children
                            {
                                VScrollView.Create(
                                    className: "flex-grow-1",
                                    children: new Children
                                    {
                                        favorites.Count > 0
                                            ? HStack.Create(
                                                className: new ClassName
                                                {
                                                    "mb-2",
                                                    "align-items-center"
                                                },
                                                gap: 3,
                                                children: new Children
                                                {
                                                    H5.Create(text: $"Favorites ({{0}}/{{1}})|~{onlineFavoritesCount}|~{State.favorites.Count}"),
                                                    FlexibleRTL.Create(className: "flex-grow-1"),
                                                })
                                            : Element.Null,
                                        favorites,
                                        friends.Count > 0
                                            ? HStack.Create(
                                                className: new ClassName
                                                {
                                                    "mb-2",
                                                    "align-items-center",
                                                    favorites.Count > 0 ? "mt-3" : null
                                                },
                                                gap: 3,
                                                children: new Children
                                                {
                                                    H5.Create(text: $"Friends ({{0}}/{{1}})|~{onlineFriendsCount}|~{State.regulars.Count}"),
                                                    FlexibleRTL.Create(className: "flex-grow-1"),
                                                })
                                            : Element.Null,
                                        friends
                                    }),
                                SmallButton.Create(action: SetupLists, label: "Refresh")
                            })
                        : Empty.Create(className: "flex-grow-1", text: "No friends found.");
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                SearchBar.Create(
                                    className: "flex-grow-1",
                                    placeholder: "Search Friends",
                                    size: AbstractInputField.Size.Small,
                                    disabled: State.empty,
                                    value: State.search,
                                    onChange: SetSearch),
                                SmallButton.Create(
                                    action: StartNewFriend,
                                    icon: BasicIcons.Plus)
                            }),
                        content
                    });
            }

            private void InitialSetup()
            {
                SetClaimEntityId(SpacetimeService.global.Db.ClaimMemberState.PlayerEntityId.Filter(Player.LocalEntityId).FirstOrDefault()?.ClaimEntityId ?? 0);
                SetRegionIndex(MobileEntityState.Get(Player.LocalEntityId).Location.Region.ToRegionIndex());

                SetupLists();
            }

            // TODO: This is all temporary until we do subscriptions for this window
            private List<Task> Tasks { get; } = new();
            private float LastLoadingTime { get; set; }
            private async void SetupLists()
            {
                var currentTime = Time.time;
                if (currentTime - LastLoadingTime < 10) return;

                LastLoadingTime = currentTime;

                CachedData.Clear();
                SetLoading(true);
                SetRegulars(RishList<FriendData>.Null);
                SetFavorites(RishList<FriendData>.Null);
                Tasks.Clear();
                foreach (var state in SpacetimeService.global.Db.FriendsState.OwnerEntityId.Filter(Player.LocalEntityId))
                {
                    if (state.IsFavorite)
                    {
                        Tasks.Add(AddFavorite(state.FriendEntityId));
                    }
                    else
                    {
                        Tasks.Add(AddRegular(state.FriendEntityId));
                    }
                }

                await Task.WhenAll(Tasks);

                SetLoading(false);
            }

            private void FriendsState_OnInsert(Global.EventContext context, Global.FriendsState row)
            {
                if (row.OwnerEntityId == Player.LocalEntityId)
                {
                    AddRegular(row.FriendEntityId);
                }
                else if (CachedData.TryGetValue(row.OwnerEntityId, out var data) && row.FriendEntityId == Player.LocalEntityId)
                {
                    data.isLocalPlayerFriend = true;
                    RefreshData(data);
                }
            }
            private void FriendsState_OnDelete(Global.EventContext context, Global.FriendsState row)
            {
                if (row.OwnerEntityId == Player.LocalEntityId)
                {
                    RemoveRegular(row.FriendEntityId);
                    CachedData.Remove(row.FriendEntityId);
                }
                else if (CachedData.TryGetValue(row.OwnerEntityId, out var data) && row.FriendEntityId == Player.LocalEntityId)
                {
                    data.isLocalPlayerFriend = false;
                    RefreshData(data);
                }
            }
            private void FriendsState_OnUpdate(Global.EventContext context, Global.FriendsState oldRow, Global.FriendsState newRow)
            {
                if (newRow.OwnerEntityId != Player.LocalEntityId) return;

                var entityId = newRow.FriendEntityId;

                if (newRow.IsFavorite)
                {
                    AddFavorite(entityId);
                    RemoveRegular(entityId);
                }
                else
                {
                    RemoveFavorite(entityId);
                    AddRegular(entityId);
                }
            }

            private void SignedInPlayerState_OnInsert(Global.EventContext context, Global.SignedInPlayerState row)
            {
                var entityId = row.EntityId;
                if (!CachedData.TryGetValue(entityId, out var data)) return;
                data.online = true;

                RefreshData(data);
            }
            private void SignedInPlayerState_OnDelete(Global.EventContext context, Global.SignedInPlayerState row)
            {
                var entityId = row.EntityId;
                if (!CachedData.TryGetValue(entityId, out var data)) return;
                data.online = false;

                RefreshData(data);
            }

            private void UserRegionState_OnUpdate(Global.EventContext context, Global.UserRegionState oldRow, Global.UserRegionState newRow)
            {
                /*if (newRow.Identity == SpacetimeService.Identity)
                {
                    SetRegionIndex(newRow.RegionId);
                } else*/
                if (EntityIdByIdentity.TryGetValue(newRow.Identity, out var entityId) && CachedData.TryGetValue(entityId, out var data))
                {
                    data.regionIndex = newRow.RegionId;
                    RefreshData(data);
                }
            }

            private void VisibilityState_OnInsert(Global.EventContext context, Global.VisibilityState row)
            {
                var entityId = row.EntityId;
                if (!CachedData.TryGetValue(entityId, out var data)) return;
                data.visibility = row.Visibility;

                RefreshData(data);
            }
            private void VisibilityState_OnUpdate(Global.EventContext context, Global.VisibilityState oldRow, Global.VisibilityState newRow)
            {
                var entityId = newRow.EntityId;
                if (!CachedData.TryGetValue(entityId, out var data)) return;
                data.visibility = newRow.Visibility;

                RefreshData(data);
            }

            private void ClaimMemberState_OnInsert(Global.EventContext context, Global.ClaimMemberState row)
            {
                var entityId = row.PlayerEntityId;
                if (entityId == Player.LocalEntityId)
                {
                    SetClaimEntityId(row.ClaimEntityId);
                    RefreshData();
                }
                else if (CachedData.TryGetValue(entityId, out var data))
                {
                    data.claimEntityId = row.ClaimEntityId;
                    RefreshData(data);
                }
            }
            private void ClaimMemberState_OnDelete(Global.EventContext context, Global.ClaimMemberState row)
            {
                var entityId = row.PlayerEntityId;
                if (entityId == Player.LocalEntityId)
                {
                    SetClaimEntityId(0);
                    RefreshData();
                }
                else if (CachedData.TryGetValue(entityId, out var data))
                {
                    data.claimEntityId = 0;
                    RefreshData(data);
                }
            }
            private void ClaimMemberState_OnUpdate(Global.EventContext context, Global.ClaimMemberState oldRow, Global.ClaimMemberState newRow)
            {
                var entityId = newRow.PlayerEntityId;
                if (entityId == Player.LocalEntityId)
                {
                    SetClaimEntityId(newRow.ClaimEntityId);
                    RefreshData();
                }
                else if (CachedData.TryGetValue(entityId, out var data))
                {
                    data.claimEntityId = newRow.ClaimEntityId;
                    RefreshData(data);
                }
            }

            private void PlayerUsernameState_OnUpdate(Global.EventContext context, Global.PlayerUsernameState oldRow, Global.PlayerUsernameState newRow)
            {
                var entityId = newRow.EntityId;
                if (!CachedData.TryGetValue(entityId, out var data)) return;
                data.username = newRow.Username;
                CachedData[entityId] = data;

                RefreshData(data);
            }

            private async Task AddRegular(ulong entityId)
            {
                var data = await GetData(entityId);
                using (ManagedContext.New())
                {
                    SetAndSortRegulars(new RishList<FriendData> { State.regulars, data });
                }
            }
            private void RemoveRegular(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var result = new RishList<FriendData>();
                    foreach (var item in State.regulars)
                    {
                        if (item.entityId == entityId) continue;
                        result.Add(item);
                    }

                    if (result.Count == State.regulars.Count) return;

                    SetRegulars(result);
                }
            }

            private async Task AddFavorite(ulong entityId)
            {
                var data = await GetData(entityId);
                using (ManagedContext.New())
                {
                    SetAndSortFavorites(new RishList<FriendData> { State.favorites, data });
                }
            }
            private void RemoveFavorite(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var result = new RishList<FriendData>();
                    foreach (var item in State.favorites)
                    {
                        if (item.entityId == entityId) continue;
                        result.Add(item);
                    }

                    if (result.Count == State.favorites.Count) return;

                    SetFavorites(result);
                }
            }

            [RequiresManagedContext]
            private void SetAndSortRegulars(RishList<FriendData> items)
            {
                Sort(ref items);

                SetRegulars(items);
            }

            [RequiresManagedContext]
            private void SetAndSortFavorites(RishList<FriendData> items)
            {
                Sort(ref items);

                SetFavorites(items);
            }

            [RequiresManagedContext]
            private void Sort(ref RishList<FriendData> items)
            {
                items.Sort((a, b) =>
                {
                    var aVisible = a.IsVisible(State.claimEntityId);
                    var bVisible = b.IsVisible(State.claimEntityId);
                    if (aVisible != bVisible)
                    {
                        return aVisible ? -1 : 1;
                    }

                    var aSameRegion = a.regionIndex == State.regionIndex;
                    var bSameRegion = a.regionIndex == State.regionIndex;

                    if (a.online && aSameRegion != bSameRegion)
                    {
                        return aSameRegion ? -1 : 1;
                    }

                    return string.Compare(a.username.value, b.username.value, StringComparison.Ordinal);
                });
            }

            private void RefreshData(FriendData newData)
            {
                using (ManagedContext.New())
                {
                    var entityId = newData.entityId;
                    var unchanged = true;

                    var regulars = new RishList<FriendData>();
                    foreach (var data in State.regulars)
                    {
                        if (unchanged && data.entityId == entityId)
                        {
                            regulars.Add(newData);
                            unchanged = false;
                        }
                        else
                        {
                            regulars.Add(data);
                        }
                    }

                    if (unchanged)
                    {
                        var favorites = new RishList<FriendData>();
                        foreach (var data in State.favorites)
                        {
                            if (unchanged && data.entityId == entityId)
                            {
                                favorites.Add(newData);
                                unchanged = false;
                            }
                            else
                            {
                                favorites.Add(data);
                            }
                        }

                        if (!unchanged)
                        {
                            SetAndSortFavorites(favorites);
                        }
                    }
                    else
                    {
                        SetAndSortRegulars(regulars);
                    }
                }
            }

            private void RefreshData()
            {
                using (ManagedContext.New())
                {
                    SetAndSortRegulars(new RishList<FriendData> { State.regulars });
                    SetAndSortFavorites(new RishList<FriendData> { State.favorites });
                }
            }

            private void SetSearch(string v) => SetSearch((RishString)v);

            private async Task<FriendData> GetData(ulong entityId)
            {
                if (!CachedData.TryGetValue(entityId, out var data))
                {
                    if (!IdentityByEntityId.TryGetValue(entityId, out var identity))
                    {
                        var userStateResults = await SpacetimeService.global.Db.UserState.RemoteQuery($"WHERE entity_id = {entityId}");
                        if (userStateResults.Length > 0)
                        {
                            var userState = userStateResults[0];
                            identity = userState.Identity;

                            IdentityByEntityId.Add(entityId, identity);
                            EntityIdByIdentity.Add(identity, entityId);
                        }
                        else
                        {
                            throw new ArgumentException($"Can't find user with entity_id = {entityId}");
                        }
                    }

                    var playerUsernameResults = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {entityId}");
                    var username = playerUsernameResults.Length > 0 ? playerUsernameResults[0].Username : "Unknown user";
                    var signedInPlayerResults = await SpacetimeService.global.Db.SignedInPlayerState.RemoteQuery($"WHERE entity_id = {entityId}");
                    var online = signedInPlayerResults.Length > 0;
                    var userRegionStateResults = await SpacetimeService.global.Db.UserRegionState.RemoteQuery($"WHERE identity = {identity.ToQueryString()}");
                    var regionIndex = userRegionStateResults.Length > 0 ? userRegionStateResults[0].RegionId : (ushort)0;

                    var visibilityResults = await SpacetimeService.global.Db.VisibilityState.RemoteQuery($"WHERE entity_id = {entityId}");
                    var visibility = visibilityResults.Length > 0 ? visibilityResults[0].Visibility : Global.VisibilityType.Public;
                    ulong claimEntityId;
                    var claimMemberState = SpacetimeService.conn.Db.ClaimMemberState.PlayerEntityId.Filter(entityId).FirstOrDefault();
                    if (claimMemberState == null)
                    {
                        var claimMemberResults = await SpacetimeService.global.Db.ClaimMemberState.RemoteQuery($"WHERE player_entity_id = {entityId}");
                        claimEntityId = claimMemberResults.Length > 0 ? claimMemberResults[0].EntityId : 0;
                    }
                    else
                    {
                        claimEntityId = claimMemberState.ClaimEntityId;
                    }
                    var isLocalPlayerFriend = SpacetimeService.global.Db.FriendsState.OwnerFriendEntityId.Filter((entityId, Player.LocalEntityId)).Any();

                    data = new FriendData
                    {
                        entityId = entityId,
                        username = username,
                        online = online,
                        visibility = visibility,
                        regionIndex = regionIndex,
                        claimEntityId = claimEntityId,
                        isLocalPlayerFriend = isLocalPlayerFriend,
                    };

                    CachedData.Add(entityId, data);
                }

                return data;
            }

            private void StartNewFriend()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(NewFriendOverlay.Create(close: CloseOverlay));
                }
            }

            private void CloseOverlay() => OnOverlay(Element.Null);
        }

        [RishValueType]
        public struct FriendsListProps
        {
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct FriendsListState
        {
            public RishString search;
            public ushort regionIndex;
            public ulong claimEntityId;
            public bool loading;
            public RishList<FriendData> regulars;
            public RishList<FriendData> favorites;

            public bool empty => regulars.Count <= 0 && favorites.Count <= 0;
        }

        public struct FriendData
        {
            public ulong entityId;
            public RishString username;
            public bool online;
            public Global.VisibilityType visibility;
            public ushort regionIndex;
            public ulong claimEntityId;
            public bool isLocalPlayerFriend;

            public bool IsVisible(ulong localPlayerClaimEntityId)
            {
                if (!online) return false;

                return visibility switch
                {
                    Global.VisibilityType.Public => true,
                    Global.VisibilityType.FriendsAndClaim => isLocalPlayerFriend || (claimEntityId > 0 && claimEntityId == localPlayerClaimEntityId),
                    Global.VisibilityType.Friends => isLocalPlayerFriend,
                    Global.VisibilityType.Private => false
                };
            }
        }
    }
}