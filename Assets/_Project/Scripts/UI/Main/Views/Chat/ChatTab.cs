using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class ChatTab : RishElement<ChatTabProps, ChatTabState>, IMountingListener, IPropsListener<ChatTabProps>
        {
            private static event Action OnChatFocus;
            private static event Action<ChatTarget> OnChatTarget;

            private bool InputActive => Props.focused || State.hasKeyboardFocus || State.dropdownOpen;

            public ChatTab()
            {
                RegisterCallback<FocusEvent>(OnFocus, EventPhase.TrickleDown);
                RegisterCallback<BlurEvent>(OnBlur, EventPhase.TrickleDown);
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.ChatTab0.Name.ValueChanged += ChatTab0Name_OnValueChanged;
                UserPrefs.ChatTab1.Name.ValueChanged += ChatTab1Name_OnValueChanged;
                UserPrefs.ChatTab2.Name.ValueChanged += ChatTab2Name_OnValueChanged;
                UserPrefs.ChatBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
                UserPrefs.UnfocusedChatBackgroundOpacity.ValueChanged += SappyState.SetUnfocusedOpacity;

                OnChatFocus += OnActivation;
                OnChatTarget += OnTarget;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.ChatTab0.Name.ValueChanged -= ChatTab0Name_OnValueChanged;
                UserPrefs.ChatTab1.Name.ValueChanged -= ChatTab1Name_OnValueChanged;
                UserPrefs.ChatTab2.Name.ValueChanged -= ChatTab2Name_OnValueChanged;
                UserPrefs.ChatBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
                UserPrefs.UnfocusedChatBackgroundOpacity.ValueChanged -= SappyState.SetUnfocusedOpacity;

                OnChatFocus -= OnActivation;
                OnChatTarget -= OnTarget;
            }

            void IPropsListener<ChatTabProps>.PropsDidChange(ChatTabProps? prev)
            {
                if (prev.HasValue && prev.Value.index == Props.index) return;

                SetOpacity(UserPrefs.ChatBackgroundOpacity);
                SetUnfocusedOpacity(UserPrefs.UnfocusedChatBackgroundOpacity);
                RishSetChannel(GlobalState.GetTabChannel(Props.index));
                RishSetTarget(GlobalState.GetTabTarget(Props.index));
            }

            void IPropsListener<ChatTabProps>.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "p-1"
                },
                gap: 1,
                children: new Children
                {
                    State.hasKeyboardFocus || Props.focused || State.hasVisibleMessages
                        ? Square.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                $"tint-wine--{Mathf.RoundToInt((State.hasKeyboardFocus || Props.focused ? State.opacity : State.unfocusedOpacity) * 100)}",
                            },
                            style: new Style
                            {
                                top = Props.focused ? 0 : 60,
                                right = 0,
                                bottom = State.hasKeyboardFocus || Props.focused ? 0 : 60,
                                left = 0
                            },
                            radius: 2)
                        : Element.Null,
                    VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            Props.focused ? null : "pointer-none"
                        },
                        gap: 1,
                        children: new Children
                        {
                            FadeDiv.Create(
                                preset: FadeDiv.Preset.Fast,
                                className: "chat-row",
                                visible: Props.focused,
                                children: HStack.Create(
                                    className: new ClassName
                                    {
                                        "flex-grow-1",
                                        "align-items-center"
                                    },
                                    gap: 1,
                                    children: new Children
                                    {
                                        SmallButton.Create(
                                            context: UIContext.HUD,
                                            icon: BasicIcons.Cog,
                                            type: SmallButton.Type.Secondary,
                                            action: SappyProps.OnSettings),
                                        MiniTabs.Create(
                                            context: UIContext.HUD,
                                            className: "flex-grow-1",
                                            index: Props.index,
                                            tabs: new RishList<RishString>
                                            {
                                                State.tab0Name,
                                                State.tab1Name,
                                                State.tab2Name
                                            },
                                            onEllipsis: SappyProps.OnTabSettings),
                                        Resizer.Create(
                                            context: UIContext.HUD,
                                            onResize: SappyProps.OnResize)
                                    })),
                            MessagesScrollView.Create(
                                tabIndex: Props.index,
                                focused: Props.focused,
                                active: State.hasKeyboardFocus,
                                onChannel: Sappy.SetChannel,
                                hasVisibleMessagesAction: OnHasVisibleMessagesChanged)
                        }),
                    Form.Create(
                        submitAction: Submit,
                        content: FadeDiv.Create(
                            className: "chat-row",
                            visible: InputActive,
                            preset: FadeDiv.Preset.Fast,
                            children: HStack.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "align-items-center"
                                },
                                gap: 1,
                                children: new Children
                                {
                                    EmotesDropdown.Create(
                                        context: UIContext.HUD,
                                        onSelection: Sappy.OnEmote,
                                        onOpen: Sappy.OnDropdownOpen),
                                    ChannelsDropdown.Create(
                                        context: UIContext.HUD,
                                        channel: State.channel,
                                        target: State.target,
                                        onSelection: Sappy.SetChannel,
                                        onOpen: Sappy.OnDropdownOpen),
                                    ChatLanguageContext.Create(
                                        className: "flex-grow-1",
                                        children: TextInput.Create(
                                            key: InputActive ? 1ul : 0ul,
                                            className: "flex-grow-1",
                                            size: AbstractInputField.Size.Small,
                                            autoFocus: true,
                                            disabled: !InputActive,
                                            context: UIContext.HUD,
                                            value: State.body,
                                            updateOnEveryKeystroke: true,
                                            onChange: Sappy.OnTextChange))
                                })))
                });

            [SapTarget]
            private void OnDropdownOpen(bool value)
            {
                SetDropdownOpen(value);
                if (!value)
                {
                    Focus();
                }
            }

            [SapTarget]
            private void OnEmote(string command)
            {
                var prevBody = State.body;
                SetBody(command);
                Submit();
                SetBody(prevBody);
            }

            private async void Submit()
            {
                if (State.body.StartsWith("/"))
                {
                    if (ChatCommands.ProcessChatCommand(State.body))
                    {
                        SetBody(string.Empty);
                        return;
                    }
                }
                else if (!State.body.IsEmpty)
                {
                    if (State.body.Contains("\\"))
                    {
                        UIState.ShowBannerNotification("Chat messages can't contain \'\\\'", NotificationSeverity.ActionDenied);
                        return;
                    }

                    var body = EscapeNames(State.body);

                    if (State.channel == VisualChannelOptions.Targeted)
                    {
                        var targetEntityId = State.target.entityId;
                        var targetName = State.target.name;
                        if (targetEntityId <= 0 && !string.Equals(State.target.name, "admin", StringComparison.InvariantCultureIgnoreCase))
                        {
                            if (PlayerUsernameState.TryFindByUsername(State.target.name, out var playerUsername))
                            {
                                targetEntityId = playerUsername.EntityId;
                            }
                            else if (!GlobalState.TryGetWhisperEntityId(State.target.name, out targetEntityId))
                            {
                                var results = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{State.target.name.ToLowerInvariant()}'");
                                if (results.Length <= 0)
                                {
                                    UIState.ShowBannerNotification("Player not found", NotificationSeverity.ActionDenied);
                                    return;
                                }

                                targetEntityId = results[0].EntityId;
                            }

                            if (playerUsername != null)
                            {
                                targetName = playerUsername.Username;
                            }
                            else
                            {
                                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = '{targetEntityId}'");
                                if (results.Length <= 0)
                                {
                                    UIState.ShowBannerNotification("Player not found", NotificationSeverity.ActionDenied);
                                    return;
                                }

                                targetName = results[0].Username;
                            }
                        }

                        if (State.target.type == ChatTargetType.Player)
                        {
                            bool signedIn;
                            if (PlayerState.TryGet(targetEntityId, out var player))
                            {
                                signedIn = player.SignedIn;
                            }
                            else
                            {
                                var results = await SpacetimeService.global.Db.SignedInPlayerState.RemoteQuery($"WHERE entity_id = '{targetEntityId}'");
                                signedIn = results.Length > 0;
                            }

                            if (!signedIn)
                            {
                                UIState.ShowBannerNotification($"{{0}} is not online|~{targetName}", NotificationSeverity.ActionDenied);
                                GlobalState.InvalidateWhisperTarget(targetEntityId);
                                return;
                            }
                        }

                        if (State.target.type == ChatTargetType.Player)
                        {
                            GlobalState.AddWhisperTarget(targetEntityId, targetName);
                        }

                        SetTarget(new ChatTarget
                        {
                            entityId = targetEntityId,
                            name = targetName,
                            type = State.target.type
                        });

                        RequestManager.Shared.PlayerChatPostTargetedMessage(body, targetEntityId, UserPrefs.ChatLanguage.Value.Code);
                        SetBody(string.Empty);
                    }
                    else
                    {
                        var channel = State.channel switch
                        {
                            VisualChannelOptions.Local => ChatChannel.Local,
                            VisualChannelOptions.General => ChatChannel.Region,
                            VisualChannelOptions.LookingForGroup => ChatChannel.LookingForGroup,
                            VisualChannelOptions.Trade => ChatChannel.Trade,
                            _ => ChatChannel.System
                        };

                        RequestManager.Shared.PlayerChatPostMessage(body, channel, UserPrefs.ChatLanguage.Value.Code);
                        SetBody(string.Empty);
                    }
                }

                if (Props.focused)
                {
                    Focus();
                }
            }

            private static string EscapeNames(string text)
            {
                const string regex = @"\((?<type>item|cargo|res|build|mob|know|skill|prof|ach|claim)=(?<name>[^)]+)\)";
                return text.Replace(regex, SappyGroup.EscapeNamesReplace);
            }

            [SapTarget]
            private static bool EscapeNamesReplace(StringBuilder builder, Match match)
            {
                var groups = match.Groups;
                var typeGroup = groups["type"];
                var nameGroup = groups["name"];

                if (!typeGroup.Success || !nameGroup.Success) return false;

                var name = nameGroup.Value;

                if (int.TryParse(name, out _)) return false;

                name = I18N.Get(name, UserPrefs.Language.Value);

                var type = typeGroup.Value;

                string entityId;
                switch (type)
                {
                    case "item":
                        if (!ItemDesc.TryGetByName(name, UserPrefs.Language.Value, out var item))
                        {
                            if (!ItemDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out item))
                            {
                                if (!ItemDesc.TryGetByName(name, null, out item)) return false;
                            }
                        }

                        entityId = $"{item.Id}";
                        break;
                    case "cargo":
                        if (!CargoDesc.TryGetByName(name, UserPrefs.Language.Value, out var cargo))
                        {
                            if (!CargoDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out cargo))
                            {
                                if (!CargoDesc.TryGetByName(name, null, out cargo)) return false;
                            }
                        }

                        entityId = $"{cargo.Id}";
                        break;
                    case "res":
                        if (!ResourceDesc.TryGetByName(name, UserPrefs.Language.Value, out var resource))
                        {
                            if (!ResourceDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out resource))
                            {
                                if (!ResourceDesc.TryGetByName(name, out resource)) return false;
                            }
                        }

                        entityId = $"{resource.Id}";
                        break;
                    case "build":
                        if (!BuildingDesc.TryGetByName(name, UserPrefs.Language.Value, out var building))
                        {
                            if (!BuildingDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out building))
                            {
                                if (!BuildingDesc.TryGetByName(name, out building)) return false;
                            }
                        }

                        entityId = $"{building.Id}";
                        break;
                    case "mob":
                        if (!EnemyDesc.TryGetByName(name, UserPrefs.Language.Value, out var enemy))
                        {
                            if (!EnemyDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out enemy))
                            {
                                if (!EnemyDesc.TryGetByName(name, out enemy)) return false;
                            }
                        }

                        entityId = $"{enemy.EnemyType}";
                        break;
                    case "know":
                        if (!KnowledgeScrollDesc.TryGetByTitle(name, UserPrefs.Language.Value, out var knowledge))
                        {
                            if (!KnowledgeScrollDesc.TryGetByTitle(name, UserPrefs.ChatLanguage.Value, out knowledge))
                            {
                                if (!KnowledgeScrollDesc.TryGetByTitle(name, out knowledge)) return false;
                            }
                        }

                        entityId = $"{knowledge.ItemId}";
                        break;
                    case "skill":
                        if (!SkillDesc.TryGetByName(name, UserPrefs.Language.Value, out var skill))
                        {
                            if (!SkillDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out skill))
                            {
                                if (!SkillDesc.TryGetByName(name, out skill)) return false;
                            }
                        }

                        if (skill.SkillCategory != SkillCategory.Adventure) return false;
                        entityId = $"{skill.Id}";
                        break;
                    case "prof":
                        if (!SkillDesc.TryGetByName(name, UserPrefs.Language.Value, out var profession))
                        {
                            if (!SkillDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out profession))
                            {
                                if (!SkillDesc.TryGetByName(name, out profession)) return false;
                            }
                        }

                        if (profession.SkillCategory != SkillCategory.Profession) return false;
                        entityId = $"{profession.Id}";
                        break;
                    case "ach":
                        if (!AchievementDesc.TryGetByName(name, UserPrefs.Language.Value, out var achievement))
                        {
                            if (!AchievementDesc.TryGetByName(name, UserPrefs.ChatLanguage.Value, out achievement))
                            {
                                if (!AchievementDesc.TryGetByName(name, out achievement)) return false;
                            }
                        }

                        entityId = $"{achievement.Id}";
                        break;
                    case "claim":
                        var claim = SpacetimeService.conn.Db.ClaimState.Name.Find(name);
                        if (claim == null || claim.Neutral) return false;
                        entityId = $"{claim.EntityId}";
                        break;
                    default: return false;
                }

                builder.Append("(");
                builder.Append(type);
                builder.Append("=");
                builder.Append(entityId);
                builder.Append(")");

                return true;
            }

            [SapTarget]
            private void OnTextChange(string v)
            {
                if (v.Length > 2 && v.StartsWith('/'))
                {
                    var match = Regex.Match(v, @"^/([a-zA-Z0-9]+)\s+(.*)$");

                    if (match.Success)
                    {
                        var command = match.Groups[1].Value.ToLowerInvariant();
                        var message = match.Groups[2].Value;

                        switch (command)
                        {
                            case "l":
                            case "local":
                            case "s":
                            case "say":
                                SetChannel(VisualChannelOptions.Local);
                                v = message;
                                break;
                            case "1":
                            case "y":
                            case "region":
                            case "general":
                                SetChannel(VisualChannelOptions.General);
                                v = message;
                                break;
                            case "3":
                            case "lfg":
                                SetChannel(VisualChannelOptions.LookingForGroup);
                                v = message;
                                break;
                            case "2":
                            case "t":
                            case "trade":
                                SetChannel(VisualChannelOptions.Trade);
                                v = message;
                                break;
                            case "r":
                            case "reply":
                                {
                                    SetChannel(VisualChannelOptions.Targeted, GlobalState.PlayerToReply);
                                    v = message;
                                }
                                break;
                            case "w":
                            case "dm":
                            case "whisper":
                                // Extract username after /w or /whisper
                                var whisperMatch = Regex.Match(message, @"^([A-Za-zÀ-ÖØ-öø-ÿ0-9]+)\s(.*)$");
                                if (whisperMatch.Success)
                                {
                                    var target = whisperMatch.Groups[1].Value;
                                    if (!string.IsNullOrWhiteSpace(target))
                                    {
                                        v = whisperMatch.Groups[2].Value;

                                        SetChannel(VisualChannelOptions.Targeted,
                                                   new ChatTarget
                                                   {
                                                       entityId = 0,
                                                       name = target,
                                                       type = ChatTargetType.Player
                                                   });
                                    }
                                }

                                break;
                            case "c1":
                            case "channel1":
                                if (TargetChannel(1))
                                {
                                    v = message;
                                }

                                break;
                            case "c2":
                            case "channel2":
                                if (TargetChannel(2))
                                {
                                    v = message;
                                }

                                break;
                            case "c3":
                            case "channel3":
                                if (TargetChannel(3))
                                {
                                    v = message;
                                }

                                break;
                            case "c4":
                            case "channel4":
                                if (TargetChannel(4))
                                {
                                    v = message;
                                }

                                break;
                            case "c5":
                            case "channel5":
                                if (TargetChannel(5))
                                {
                                    v = message;
                                }

                                break;
                            default:
                                if (Languages.Get(command) != null)
                                {
                                    UserPrefs.ChatLanguage.TargetValue = command;
                                    v = message;
                                }

                                break;
                        }
                    }
                }

                SetBody(v);
            }

            private bool TargetChannel(int id)
            {
                var target = GlobalState.GetChannel(id);
                if (target.entityId > 0)
                {
                    SetChannel(VisualChannelOptions.Targeted, target);
                    return true;
                }

                return false;
            }

            private void ChatTab0Name_OnValueChanged(string value) => SetTab0Name(value);
            private void ChatTab1Name_OnValueChanged(string value) => SetTab1Name(value);
            private void ChatTab2Name_OnValueChanged(string value) => SetTab2Name(value);

            private void OnActivation()
            {
                Focus();
                SetHasKeyboardFocus(true);
            }

            private void OnTarget(ChatTarget target) => SetChannel(VisualChannelOptions.Targeted, target);

            private void OnFocus(FocusEvent evt) => SetHasKeyboardFocus(true);
            private void OnBlur(BlurEvent evt) => SetHasKeyboardFocus(false);

            public static void Activate() => OnChatFocus?.Invoke();

            public static void Whisper(ulong entityId, string username)
            {
                OnChatTarget?.Invoke(new ChatTarget
                {
                    entityId = entityId,
                    name = username,
                    type = ChatTargetType.Player
                });
                Activate();
            }

            [SapTarget]
            private void SetChannel(VisualChannelOptions channel, ChatTarget target)
            {
                SetChannel(channel);
                SetTarget(target);
            }

            private void SetChannel(VisualChannelOptions value)
            {
                GlobalState.SaveTabChannel(Props.index, value);
                RishSetChannel(value);
            }

            private void SetTarget(ChatTarget value)
            {
                GlobalState.SaveTabTarget(Props.index, value);
                RishSetTarget(value);
            }

            private void OnHasVisibleMessagesChanged(bool hasVisibleMessages) => SetHasVisibleMessages(hasVisibleMessages);
        }

        [RishValueType]
        public struct ChatTabProps
        {
            public int index;
            public bool focused;

            [IgnoreComparison]
            public Action onSettings;

            [IgnoreComparison]
            public Action<int> onTabSettings;

            [IgnoreComparison]
            public Action<Vector2> onResize;
        }

        [RishValueType]
        public struct ChatTabState
        {
            public RishString tab0Name;
            public RishString tab1Name;
            public RishString tab2Name;

            public bool hasKeyboardFocus;
            public bool dropdownOpen;
            public VisualChannelOptions channel;
            public ChatTarget target;
            public RishString body;
            public float opacity;
            public float unfocusedOpacity;
            public bool hasVisibleMessages;

            [Default]
            private static ChatTabState Default => new()
            {
                tab0Name = UserPrefs.ChatTab0.Name.Value,
                tab1Name = UserPrefs.ChatTab1.Name.Value,
                tab2Name = UserPrefs.ChatTab2.Name.Value
            };
        }
    }
}