using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;

using SpacetimeDB;

namespace BitCraft.UI.Randy
{
#if BITCRAFT_PRODUCTION
    public partial class UserModerationModal : RishElement<UserModerationModalProps>
    {
        protected override Element Render() => Element.Null;
    }
#else
    public partial class UserModerationModal : RishElement<UserModerationModalProps, UserModerationModalState>, IPropsListener
    {
        public enum EntityType { Item, Cargo, Collectible }

        private Action<string> DebouncedOneOffQuery { get; }
        private Task SearchTask { get; set; }

        public UserModerationModal()
        {
            DebouncedOneOffQuery = FUtil.Debounce<string>(
                StartSearchTask,
                500
            );
        }

        void IPropsListener.PropsDidChange()
        {
            if (!State.username.IsEmpty)
            {
                return;
            }

            SetUsername(Props.username);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            return UniqueModal.Create(
                type: ModalType.UserModeration,
                size: Modal.Size.XXL,
                title: "User Moderation",
                content: VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        SmallButton.Create(
                            label: "Clear Chat Tabs",
                            soundType: ButtonType.CheatButton,
                            action: OnClickClearAllChatTabs),
                        FlexibleRTL.Create(),
                        TextInput.Create(
                            value: State.username,
                            displayValue: "Username",
                            displayValueIsPlaceholder: true,
                            invalid: State.invalid,
                            updateOnEveryKeystroke: true,
                            autoFocus: State.username.IsEmpty,
                            onChange: SetUsername),
                        SmallButton.Create(
                            label: "View Chat History",
                            soundType: ButtonType.CheatButton,
                            disabled: State.invalid,
                            action: ViewChats),
                        SmallTabsAutoNavigator.Create(
                            className: new ClassName
                            {
                                "mt-2",
                                "user-moderation-content",
                                State.invalid ? "alpha-8" : "alpha-100"
                            },
                            gap: 2,
                            tabs: new RishList<SmallTab>
                            {
                                new()
                                {
                                    title = "Support",
                                    content = SupportTab.Create(State)
                                },
                            })
                    }));
        }

        private void ViewChats()
        {
            if (State.userEntityId > 0)
            {
                OnClickViewUserChatHistory(State.userEntityId, State.username);
            }
            else
            {
                UIState.ShowBannerNotification("Invalid username", NotificationSeverity.ActionDenied);
            }
        }

        private void SetUsername(string v)
        {
            SetUsername((RishString)v);

            DebouncedOneOffQuery?.Invoke(v);
        }

        private void StartSearchTask(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                SetUserEntityId(0);
                return;
            }

            if (SearchTask != null)
            {
                SearchTask.Dispose();
                SearchTask = null;
            }

            SearchTask = Task.Run(SearchUsername);
        }

        private async void SearchUsername()
        {
            try
            {
                var (success, result) = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{State.username.ToLower()}'").SetTimeout(5000);
                if (!success)
                {
                    UIState.ShowBannerNotification("Search username request timed out", NotificationSeverity.ActionDenied);
                }
                else
                {
                    var playerState = result.FirstOrDefault();
                    var entityId = playerState?.EntityId ?? 0;
                    SetUserEntityId(entityId);
                }
            }
            catch (Exception e)
            {
                UIState.ShowBannerNotification("Failed to find player", NotificationSeverity.ActionDenied);
            }
            finally
            {
                SearchTask = null;
            }
        }

        private static void OnClickViewUserChatHistory(ulong userEntityId, string username)
        {
            // var match = ChatState.CustomChatMessages.SingleOrDefault(x => x.CustomKey == username);
            //
            // if (string.IsNullOrWhiteSpace(match.CustomKey))
            // {
            //     // Do not add the tab in that Chat UI if username is not found
            //     if (SpacetimeService.conn.Db.PlayerUsernameState.Username.Find(username) != null) //DAB Note: This should be a one-off request as we might not be subscribed to player
            //     {
            //         var existingMessages = SpacetimeService.conn.Db.ChatMessageState.Iter().Where(cm => cm.Username == username).Reverse(); // To display oldest to newest in chat area
            //         ChatState.AddCustomMessageGroup(username, existingMessages);
            //     }
            //     else
            //     {
            //         UIState.ShowBannerNotification($"Player not found with Username '{username}'");
            //     }
            // }
        }

        private static void OnClickClearAllChatTabs()
        {
            // foreach (var customKey in ChatState.CustomChatMessages.Select(x => x.CustomKey).ToList())
            // {
            //     ChatState.RemoveCustomMessageGroup(customKey);
            // }
        }
    }
#endif

    [RishValueType]
    public struct UserModerationModalProps
    {
        public RishString username;
    }

    [RishValueType]
    public struct UserModerationModalState
    {
        public RishString username;
        public ulong userEntityId;

        public bool invalid => userEntityId <= 0;
    }
}