using System;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine.UIElements.Experimental;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class Message : RishElement<MessageProps, MessageState>, IMountingListener, IPropsListener<MessageProps>
        {
            public Message()
            {
                RegisterCallback<PointerDownLinkTagEvent>(OnLink);
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.ProfanityFilter.ValueChanged += SetProfanityFilter;
                UserPrefs.ChatShowTimestamps.ValueChanged += SetShowTimestamp;
                UserPrefs.ChatShowChannelTag.ValueChanged += SetShowChannel;
                UserPrefs.ChatTextSize.ValueChanged += SetTextSize;

                UserPrefs.UITheme.ValueChanged += OnThemeChange;

                SpacetimeService.conn.Db.PlayerUsernameState.OnInsert += PlayerUsernameState_OnInsert;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
                SpacetimeService.global.Db.ChatChannelState.OnUpdate += ChatChannelState_OnUpdate;
                GlobalState.OnTargetsUpdate += SetupChannelSlot;
            }
            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.ProfanityFilter.ValueChanged -= SetProfanityFilter;
                UserPrefs.ChatShowTimestamps.ValueChanged -= SetShowTimestamp;
                UserPrefs.ChatShowChannelTag.ValueChanged -= SetShowChannel;
                UserPrefs.ChatTextSize.ValueChanged -= SetTextSize;

                UserPrefs.UITheme.ValueChanged += OnThemeChange;

                SpacetimeService.conn.Db.PlayerUsernameState.OnInsert -= PlayerUsernameState_OnInsert;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
                SpacetimeService.global.Db.ChatChannelState.OnUpdate -= ChatChannelState_OnUpdate;
                GlobalState.OnTargetsUpdate -= SetupChannelSlot;
            }

            void IPropsListener<MessageProps>.PropsDidChange(MessageProps? prev)
            {
                if (!prev.HasValue || prev.Value.authorEntityId != Props.authorEntityId)
                {
                    SetAuthorUsername(Props.authorUsername);
                }
                if (!prev.HasValue || prev.Value.target.entityId != Props.target.entityId)
                {
                    SetupTargetName();
                    SetupChannelSlot();
                }
                if (!prev.HasValue || prev.Value.titleId != Props.titleId)
                {
                    SetupTitle();
                }
            }
            void IPropsListener<MessageProps>.PropsWillChange() { }

            // [SkipI18n(SkipI18nAttribute.FSkipType.DontReformatStrings)] // This seems to not be working
            protected override Element Render()
            {
                var authoredByLocalPlayer = Props.authorEntityId == Player.LocalEntityId;
                var text = Hyperlinks.Parse(Props.channel == ChatChannel.System
                    ? I18N.Get(Props.body.value)
                    : $"<noparse>{(State.profanityFilter ? ProfanityFilter.Censor(Props.body) : Props.body)}</noparse>", Props.channel != ChatChannel.System);
                if (Props.script.HasValue)
                {
                    text = text.InsertScript(Props.script.Value);
                }
                const string authorColor = "#FFE45C";
                if (Props.target.entityId > 0 && Props.target.type == ChatTargetType.Player)
                {
                    text = Props.authorEntityId == Player.LocalEntityId && Props.target.entityId != Player.LocalEntityId
                        ? $"To <color={{0}}>[<link=channel>{{1}}</link>]</color> {{2}}|~{authorColor}|~{I18N.DontLocalize(State.targetName)}|~{text}"
                        : $"{{0}}<color={{1}}>[<link=whisper>{{2}}</link>]</color> whispers {{3}}|~{State.title}|~{authorColor}|~{I18N.DontLocalize(GetAuthorUsername())}|~{text}";
                }
                else
                {
                    var authorUsername = GetAuthorUsername();

                    if (!string.IsNullOrWhiteSpace(authorUsername))
                    {
                        text = $"{{0}}<color={{1}}>[<link=whisper>{{2}}</link>]</color> {{3}}|~{State.title}|~{authorColor}|~{I18N.DontLocalize(authorUsername)}|~{text}";
                    }

                    if (State.showChannel && Props.channel != ChatChannel.System)
                    {
                        var channelTag = Props.channel switch
                        {
                            ChatChannel.Local => "Local",
                            ChatChannel.Region => "Region",
                            ChatChannel.LookingForGroup => "Looking For Group",
                            ChatChannel.Trade => "Trade",
                            _ => I18N.DontLocalize(State.targetName.value)
                        };

                        text = $"[<link=channel>{{0}}</link>] {{1}}|~{channelTag}|~{text}";
                    }
                }
                if (State.showTimestamp)
                {
                    text = $"[<style=monospace>{{0}}</style>] {{1}}|~{TimeFormat.DateTime(Props.timestamp)}|~{text}";
                }

                var style = State.textSize switch
                {
                    UserPrefs.ChatTextSizeOption.Small => "chat-small",
                    UserPrefs.ChatTextSizeOption.Default => "chat-default",
                    UserPrefs.ChatTextSizeOption.Large => "chat-large",
                    UserPrefs.ChatTextSizeOption.ExtraLarge => "chat-xlarge",
                    UserPrefs.ChatTextSizeOption.ExtraExtraLarge => "chat-xxlarge"
                };

                var content = FadeDiv.Create(
                    visible: Props.visible,
                    preset: Props.focused ? FadeDiv.Preset.Immediate : FadeDiv.Preset.Slow,
                    keepChildrenWhenInvisible: true,
                    children: Label.Create(
                        className: new ClassName
                        {
                            "chat-message",
                            style,
                            new ClassName
                                {
                                    "text-drop-shadow",
                                    Props.channel switch
                                    {
                                        ChatChannel.Local => "text-local-hud",
                                        ChatChannel.Region => "text-region-hud",
                                        ChatChannel.LookingForGroup => "text-lfg-hud",
                                        ChatChannel.Trade => "text-trade-hud",
                                        ChatChannel.Global => Props.target.type == ChatTargetType.Player ? "text-whisper-hud" : GlobalState.GetChannelTextClass(State.channelSlotIndex, hud: true),
                                        ChatChannel.System => "text-system-hud"
                                    }
                                }
                        },
                        parseEscapeSequences: false,
                        text: I18N.Get($"<style={{0}}>{{1}}</style>|~{style}|~{text}".InsertScript(UserPrefs.Language.Value.Script))));

                if (authoredByLocalPlayer)
                {
                    return content;
                }

                var contextMenuEntries = new RishList<ContextualEntry>
                {
                    new()
                    {
                        label = "Whisper",
                        action = Sappy.Whisper
                    }
                };
                if (!SpacetimeService.global.Db.FriendsState.OwnerFriendEntityId.Filter((Player.LocalEntityId, Props.authorEntityId)).Any())
                {
                    contextMenuEntries.Add(new ContextualEntry
                    {
                        label = "Add to Friends",
                        action = Sappy.AddFriend
                    });
                }
                contextMenuEntries.Add(new RishList<ContextualEntry>
                {
                    new()
                    {
                        label = BlockedPlayers.IsBlocked(Props.authorEntityId) ? "Unmute" : "Mute",
                        action = Sappy.ToggleMute
                    },
                    new()
                    {
                        label = "Report",
                        action = Sappy.StartReport
                    }
                });

                return SimpleContextual.Create(content: content, entries: contextMenuEntries);
            }

            private void OnLink(PointerDownLinkTagEvent evt)
            {
                if (evt.button != 0) return;
                switch (evt.linkID)
                {
                    case "whisper":
                        Whisper();
                        break;
                    case "channel":
                        TargetChannel();
                        break;
                }
            }

            [SapTarget]
            private void Whisper()
            {
                if (Props.authorEntityId == Player.LocalEntityId) return;
                OnChannel(VisualChannelOptions.Targeted, new ChatTarget
                {
                    entityId = Props.authorEntityId,
                    name = Props.authorUsername,
                    type = ChatTargetType.Player
                });
            }

            [SapTarget]
            private void AddFriend() => SpacetimeService.global.Reducers.AddFriend(Props.authorEntityId);

            private void TargetChannel()
            {
                VisualChannelOptions channel;
                ChatTarget target;
                if (Props.target.entityId > 0)
                {
                    channel = VisualChannelOptions.Targeted;
                    target = Props.target;
                    target.name = State.targetName;
                }
                else
                {
                    channel = Props.channel switch
                    {
                        ChatChannel.Local => VisualChannelOptions.Local,
                        ChatChannel.Region => VisualChannelOptions.General,
                        ChatChannel.LookingForGroup => VisualChannelOptions.LookingForGroup,
                        ChatChannel.Trade => VisualChannelOptions.Trade
                    };
                    target = default;
                }

                OnChannel(channel, target);
            }

            [SapTarget]
            private void StartReport()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new PlayerReport.Takeover
                    {
                        entityId = Props.messageEntityId,
                        message = $"<noparse>{(State.profanityFilter ? ProfanityFilter.Censor(Props.body) : Props.body)}</noparse>",
                        reportContextTypeCode = Props.target.entityId > 0
                            ? ReportContextTypeCode.TargetedMessage
                            : ReportContextTypeCode.ChatMessage
                    });
                }
            }

            [SapTarget]
            private void ToggleMute()
            {
                if (!BlockedPlayers.IsBlocked(Props.authorEntityId))
                {
                    BlockedPlayers.BlockWithTakeover(Props.authorEntityId, Props.authorUsername);
                }
                else
                {
                    BlockedPlayers.Unblock(Props.authorEntityId);
                }
            }

            private string GetAuthorUsername()
            {
                var username = Props.authorUsername.IsEmpty ? State.authorUsername : Props.authorUsername;

                if (username.IsEmpty && Props.authorEntityId > 0)
                {
                    return $"player{Props.authorEntityId}";
                }

                return username;
            }

            private void OnThemeChange(UserPrefs.UIThemeOption v) => SetDarkMode(v == UserPrefs.UIThemeOption.Dark);

            private void SetupChannelSlot() => SetChannelSlotIndex(GlobalState.GetChannelSlotIndex(Props.target.entityId));

            private void PlayerUsernameState_OnInsert(EventContext ctx, PlayerUsernameState insertedValue)
            {
                if (insertedValue.EntityId == Props.target.entityId)
                {
                    SetupTargetName(insertedValue);
                }
            }
            private void PlayerUsernameState_OnUpdate(EventContext ctx, PlayerUsernameState prevValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId == Props.target.entityId)
                {
                    SetupTargetName(newValue);
                }
            }

            private void ChatChannelState_OnUpdate(Global.EventContext ctx, Global.ChatChannelState prevValue, Global.ChatChannelState newValue)
            {
                if (newValue.EntityId == Props.target.entityId)
                {
                    SetupTargetName(newValue);
                }
            }

            private void SetupTargetName()
            {
                if (!Props.target.name.IsEmpty)
                {
                    SetTargetName(Props.target.name);
                    return;
                }

                if (GlobalState.TryGetTargetName(Props.target.entityId, out var username))
                {
                    SetTargetName(username);
                }
                else if (PlayerUsernameState.TryGet(Props.target.entityId, out var targetPlayerUsername))
                {
                    SetupTargetName(targetPlayerUsername);
                }
                else
                {
                    var chatChannel = SpacetimeService.global.Db.ChatChannelState.EntityId.Find(Props.target.entityId);
                    if (chatChannel != null)
                    {
                        SetupTargetName(chatChannel);
                    }
                    else
                    {
                        SetTargetName(string.Empty);
                    }
                }
            }

            [SkipI18n]
            private void SetupTitle()
            {
                if (CollectibleDesc.TryGet(Props.titleId, out var collectible) &&
                    !string.IsNullOrWhiteSpace(collectible.Color) &&
                    !string.IsNullOrWhiteSpace(collectible.DisplayString))
                {
                    var titleColor = collectible.Color;
                    SetTitle($"<color={titleColor}>{collectible.DisplayString}</color> ");
                }
                else
                {
                    SetTitle(string.Empty);
                }
            }

            private void SetupTargetName(PlayerUsernameState state) => SetTargetName(state?.Username);
            private void SetupTargetName(Global.ChatChannelState state) => SetTargetName(state?.Name);
        }

        [RishValueType]
        public struct MessageProps
        {
            public ulong messageEntityId;
            public bool focused;
            public bool visible;

            public DateTime timestamp;
            public ChatChannel channel;
            public ChatTarget target;
            public ulong authorEntityId;
            public int titleId;
            public RishString authorUsername;
            public RishString body;
            public Scripts? script;

            [IgnoreComparison]
            public Action<VisualChannelOptions, ChatTarget> onChannel;
        }

        [RishValueType]
        public struct MessageState
        {
            public bool showTimestamp;
            public bool showChannel;
            public bool profanityFilter;
            public UserPrefs.ChatTextSizeOption textSize;
            public RishString authorUsername;
            public RishString targetName;
            public RishString title;
            public bool darkMode;
            public int channelSlotIndex;

            [Default]
            private static MessageState Default => new()
            {
                profanityFilter = UserPrefs.ProfanityFilter.Value,
                showTimestamp = UserPrefs.ChatShowTimestamps.Value,
                showChannel = UserPrefs.ChatShowChannelTag.Value,
                darkMode = UserPrefs.UITheme.Value == UserPrefs.UIThemeOption.Dark,
                textSize = UserPrefs.ChatTextSize.Value
            };
        }
    }
}