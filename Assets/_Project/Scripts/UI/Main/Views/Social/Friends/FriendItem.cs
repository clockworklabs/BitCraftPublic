using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class FriendItem : RishElement<FriendItemProps, FriendItemState>, IPropsListener<FriendItemProps>
        {
            void IPropsListener<FriendItemProps>.PropsDidChange(FriendItemProps? prev)
            {
                if (!prev.HasValue || prev.Value.regionIndex != Props.regionIndex)
                {
                    SetRegionName(SpacetimeService.global.Db.WorldRegionNameState.Id.Find(Props.regionIndex)?.PlayerFacingName ?? "Unknown Region");
                }
            }
            void IPropsListener<FriendItemProps>.PropsWillChange() { }

            protected override Element Render() => SimpleContextual.Create(
                entries: new RishList<ContextualEntry>
                {
                    new ContextualEntry
                    {
                        label = "Whisper",
                        action = Whisper,
                        disabled = !Props.online
                    },
                    Props.isFavorite
                        ? new ContextualEntry
                        {
                            label = "Remove from favorites",
                            action = RemoveFavorite
                        }
                        : new RishList<ContextualEntry>
                        {
                            new()
                            {
                                label = "Add to favorites",
                                action = AddFavorite
                            },
                            new()
                            {
                                label = "Remove",
                                action = StartRemoveFriend
                            }
                        }
                },
                content: ListItem.Create(
                    className: Props.online ? "text-azure" : "text-fog",
                    prefixData: new Children
                    {
                        // TODO: Player portrait,
                        Icon.Create(className: Props.online ? Props.sameRegion ? "text-green" : "text-sea" : "text-fog", symbol: BasicIcons.Diamond, size: 1)
                    },
                    title: Props.username,
                    metadata: Props.online ? $"{{0}} (R{{1}})|~{State.regionName}|~{Props.regionIndex}" : "Offline",
                    actions: SmallButton.Create(action: Whisper, disabled: !Props.online, icon: BasicIcons.Talk)));

            private void AddFavorite() => SpacetimeService.global.Reducers.AddFavoriteFriend(Props.entityId);

            private void StartRemoveFriend()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(RemoveFriendOverlay.Create(playerEntityId: Props.entityId, username: Props.username, close: CloseOverlay));
                }
            }
            private void RemoveFavorite() => SpacetimeService.global.Reducers.RemoveFavoriteFriend(Props.entityId);
            private void Whisper() => ChatArea.ChatTab.Whisper(Props.entityId, Props.username);

            private void CloseOverlay() => OnOverlay(Element.Null);
        }

        [RishValueType]
        public struct FriendItemProps
        {
            public ulong entityId;
            public bool isFavorite;
            public RishString username;
            public bool online;
            public ushort regionIndex;
            public ushort localPlayerRegionIndex;

            public Action<Element> onOverlay;

            public bool sameRegion => localPlayerRegionIndex == regionIndex;
        }

        [RishValueType]
        public struct FriendItemState
        {
            public RishString regionName;
        }
    }
}