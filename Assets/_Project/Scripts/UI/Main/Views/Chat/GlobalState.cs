using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using BitCraft.Global;
using BitCraft.Internationalization;
using RishUI;
using Sappy;
using UnityEngine;
using ChatChannel = BitCraft.Spacetime.ChatChannel;
using ChatMessageState = BitCraft.Spacetime.ChatMessageState;
using EventContext = BitCraft.Spacetime.EventContext;
using ListExtensions = Unity.Collections.ListExtensions;
using MobileEntityState = BitCraft.Spacetime.MobileEntityState;
using SkillDesc = BitCraft.Spacetime.SkillDesc;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public static partial class GlobalState
        {
            private const int LocalChatMaxRadius = UserPrefs.MinRenderDistance;
            private const int HistoryWindowSeconds = 24 * 60 * 60;

            public static event Action<int> OnDirtyTab;
            public static event Action OnTargetsUpdate;

            private static List<MessageData> AllMessages { get; } = new();
            private static List<MessageData>[] TabMessages { get; } = { new(), new(), new() };
            private static IReadOnlyList<MessageData>[] ReadOnlyTabMessages { get; } = { TabMessages[0].AsReadOnly(), TabMessages[1].AsReadOnly(), TabMessages[2].AsReadOnly() };

            private static uint LocalPlayerDimension { get; set; }
            private static LargeHexTile LocalPlayerLocation { get; set; }

            private static List<ChatTarget> Channels { get; } = new();
            private static IReadOnlyList<ChatTarget> ReadOnlyChannels { get; } = Channels.AsReadOnly();
            private static readonly Dictionary<ulong, int> ChannelsByEntityId = new();

            private static List<ChatTarget> Whispers { get; } = new();
            private static IReadOnlyList<ChatTarget> ReadOnlyWhispers { get; } = Whispers.AsReadOnly();
            private static readonly Dictionary<ulong, int> WhispersByEntityId = new();

            private static Dictionary<ulong, ChatTarget> AllTargets { get; } = new();

            public static ChatTarget PlayerToReply { get; private set; }

            private static readonly HashSet<ulong> SubscribedChannels = new();

            private static Dictionary<int, VisualChannelOptions> TabsChannel { get; } = new();
            private static Dictionary<int, ChatTarget> TabsTarget { get; } = new();
            public static int SelectedTabIndex { get; set; }

            private static bool Subscribed { get; set; }

            [RuntimeInitializeOnLoadMethod]
            private static void RuntimeInitializeOnLoad()
            {
                GameInitializer.onLoadingProgress += OnLoadingProgress;
                GameInitializer.OnDisconnectToTitleScreen += ClearMessages;
            }

            private static void OnLoadingProgress(float value, string message)
            {
                if (value < 1)
                {
                    Unsubscribe();
                }
                else
                {
                    Subscribe();
                }
            }

            private static void Subscribe()
            {
                if (Subscribed) return;

                Subscribed = true;

                SpacetimeService.global.Db.ChatMessageState.OnInsert += TargetedChatMessageState_OnInsert;
                SpacetimeService.global.Db.ChatMessageState.OnDelete += TargetedChatMessageState_OnDelete;
                SpacetimeService.global.Db.ChatMessageState.OnUpdate += TargetedChatMessageState_OnUpdate;
                SpacetimeService.global.Db.DirectMessageState.OnInsert += DirectMessageState_OnInsert; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
                SpacetimeService.global.Db.DirectMessageState.OnDelete += DirectMessageState_OnDelete; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
                SpacetimeService.global.Db.DirectMessageState.OnUpdate += DirectMessageState_OnUpdate; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
                SpacetimeService.conn.Db.ChatMessageState.OnInsert += ChatMessageState_OnInsert;
                SpacetimeService.conn.Db.ChatMessageState.OnDelete += ChatMessageState_OnDelete;
                SpacetimeService.conn.Db.ChatMessageState.OnUpdate += ChatMessageState_OnUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;
                PlayerChatChannels.OnChannelsUpdate.Add(Sappy.SetChannels);
                MainSceneController.OnExperienceGained += OnExperienceGained;
                LevelUpEffectManager.OnLevelUpNearby += OnLevelUpNearby;
                Player.OnItemExtracted += OnItemAcquired;
                DialogueContext.OnNext += OnNPCDialogue;

                UserPrefs.ChatTab0.OnFiltersChange += SetupTab0;
                UserPrefs.ChatTab1.OnFiltersChange += SetupTab1;
                UserPrefs.ChatTab2.OnFiltersChange += SetupTab2;

                Init();
            }

            private static void Unsubscribe()
            {
                if (!Subscribed) return;

                Subscribed = false;

                SpacetimeService.global.Db.ChatMessageState.OnInsert -= TargetedChatMessageState_OnInsert;
                SpacetimeService.global.Db.ChatMessageState.OnDelete -= TargetedChatMessageState_OnDelete;
                SpacetimeService.global.Db.ChatMessageState.OnUpdate -= TargetedChatMessageState_OnUpdate;
                SpacetimeService.global.Db.DirectMessageState.OnInsert -= DirectMessageState_OnInsert; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
                SpacetimeService.global.Db.DirectMessageState.OnDelete -= DirectMessageState_OnDelete; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
                SpacetimeService.global.Db.DirectMessageState.OnUpdate -= DirectMessageState_OnUpdate; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
                SpacetimeService.conn.Db.ChatMessageState.OnInsert -= ChatMessageState_OnInsert;
                SpacetimeService.conn.Db.ChatMessageState.OnDelete -= ChatMessageState_OnDelete;
                SpacetimeService.conn.Db.ChatMessageState.OnUpdate -= ChatMessageState_OnUpdate;
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;
                PlayerChatChannels.OnChannelsUpdate.Remove(Sappy.SetChannels);
                MainSceneController.OnExperienceGained -= OnExperienceGained;
                LevelUpEffectManager.OnLevelUpNearby -= OnLevelUpNearby;
                Player.OnItemExtracted -= OnItemAcquired;
                DialogueContext.OnNext -= OnNPCDialogue;

                UserPrefs.ChatTab0.OnFiltersChange -= SetupTab0;
                UserPrefs.ChatTab1.OnFiltersChange -= SetupTab1;
                UserPrefs.ChatTab2.OnFiltersChange -= SetupTab2;
            }

            private static void Init()
            {
                SetLocationBasedState(MobileEntityState.Get(Player.LocalEntityId));
                SetChannels(PlayerChatChannels.GetChannels());
                LoadRecentMessages();
                SetupTab0();
                SetupTab1();
                SetupTab2();
            }

            private static void LoadRecentMessages()
            {
                var cutoff = ServerTime.CurrentTime / 1000 - HistoryWindowSeconds;
                var knownIds = new HashSet<ulong>(AllMessages.Select(message => message.entityId));
                var previousCount = AllMessages.Count;

                void AddHistory(MessageData? message)
                {
                    if (message is { } data && knownIds.Add(data.entityId))
                    {
                        AllMessages.Add(data);
                    }
                }

                foreach (var row in SpacetimeService.conn.Db.ChatMessageState.Iter())
                {
                    if (row.Timestamp >= cutoff && row.ChannelId != (int)ChatChannel.Local)
                    {
                        AddHistory(ReadChatMessage(row));
                    }
                }
                foreach (var row in SpacetimeService.global.Db.ChatMessageState.Iter())
                {
                    if (row.Timestamp >= cutoff)
                    {
                        AddHistory(ReadTargetedMessage(row, false));
                    }
                }
                foreach (var row in SpacetimeService.global.Db.DirectMessageState.Iter())
                {
                    if (row.Timestamp >= cutoff)
                    {
                        AddHistory(ReadDirectMessage(row, false));
                    }
                }

                if (AllMessages.Count != previousCount)
                {
                    AllMessages.Sort((left, right) => left.timestamp.CompareTo(right.timestamp));
                }
            }

            private static void ClearMessages()
            {
                AllMessages.Clear();
                BlockedPlayers.ClearCache();
                foreach (var messages in TabMessages)
                {
                    messages.Clear();
                }
                PlayerToReply = default;
            }

            public static IReadOnlyList<MessageData> GetMessages(int tabIndex) => ReadOnlyTabMessages[tabIndex];

            public static IReadOnlyList<ChatTarget> GetChannels() => ReadOnlyChannels;
            public static int GetChannelSlotIndex(ulong entityId) => ChannelsByEntityId.GetValueOrDefault(entityId, -1);

            [SkipI18n] // USS class names must not be localized or reformatted.
            public static string GetChannelTextClass(int slotIndex, bool hud = false)
            {
                var color = slotIndex switch
                {
                    1 => "channel-2",
                    2 => "channel-3",
                    3 => "channel-4",
                    4 => "channel-5",
                    _ => "channel"
                };
                return hud ? $"text-{color}-hud" : $"text-{color}";
            }

            public static ChatTarget GetChannel(int id)
            {
                var index = id - 1;
                if (index < 0 || index >= Channels.Count) return default;
                return Channels[index];
            }
            public static IReadOnlyList<ChatTarget> GetWhispers() => ReadOnlyWhispers;

            private static void SetupTab0() => SetupTab(0);
            private static void SetupTab1() => SetupTab(1);
            private static void SetupTab2() => SetupTab(2);
            private static void SetupTab(int index)
            {
                var prefs = index switch
                {
                    0 => UserPrefs.ChatTab0,
                    1 => UserPrefs.ChatTab1,
                    2 => UserPrefs.ChatTab2
                };
                var messages = TabMessages[index];
                messages.Clear();
                foreach (var message in AllMessages)
                {
                    if (PassFilters(message, prefs))
                    {
                        messages.Add(message);
                    }
                }

                OnDirtyTab?.Invoke(index);
            }

            private static void ChatMessageState_OnInsert(EventContext ctx, ChatMessageState insertedValue)
            {
                if (ReadChatMessage(insertedValue) is { } message) Add(message);
            }

            private static MessageData? ReadChatMessage(ChatMessageState insertedValue)
            {
                var channel = (ChatChannel)insertedValue.ChannelId;

                if (BlockedPlayers.IsBlocked(insertedValue.OwnerEntityId))
                {
                    return null;
                }

                if (insertedValue.OwnerEntityId != Player.LocalEntityId && channel == ChatChannel.Local &&
                    (!MobileEntityState.TryGet(insertedValue.OwnerEntityId, out var authorMobileEntity) ||
                     authorMobileEntity.Dimension != LocalPlayerDimension ||
                     authorMobileEntity.Location.ParentLargeTile.DistanceTo(LocalPlayerLocation) > LocalChatMaxRadius))
                {
                    return null;
                }

                return new MessageData
                {
                    entityId = insertedValue.EntityId,
                    timestamp = DateTime.Now - TimeSpan.FromMilliseconds(ServerTime.CurrentTime - (long)insertedValue.Timestamp * 1000),
                    channel = channel,
                    authorEntityId = insertedValue.OwnerEntityId,
                    //authorUsername = insertedValue.Username, //I18N
                    authorUsername = insertedValue.Username[(insertedValue.Username.IndexOf('/') + 1)..],
                    body = insertedValue.Text,
                    script = insertedValue.Script,
                    titleId = insertedValue.TitleId,
                };
            }
            private static void ChatMessageState_OnUpdate(EventContext context, ChatMessageState oldValue, ChatMessageState newValue)
            {
                var findIndex = AllMessages.FindIndex(m => m.entityId == newValue.EntityId);
                if (findIndex >= 0)
                {
                    var messageData = AllMessages[findIndex];
                    messageData.body = newValue.Text;
                    AllMessages[findIndex] = messageData;

                    if (PassFilters(messageData, UserPrefs.ChatTab0))
                    {
                        var tabIndex = TabMessages[0].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[0][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(0);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab1))
                    {
                        var tabIndex = TabMessages[1].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[1][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(1);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab2))
                    {
                        var tabIndex = TabMessages[2].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[2][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(2);
                        }
                    }
                }
            }
            private static void ChatMessageState_OnDelete(EventContext ctx, ChatMessageState deletedValue) => Delete(deletedValue.EntityId);

            private static void TargetedChatMessageState_OnInsert(Global.EventContext ctx, Global.ChatMessageState insertedValue)
            {
                if (ReadTargetedMessage(insertedValue, true) is { } message) Add(message);
            }

            private static MessageData? ReadTargetedMessage(Global.ChatMessageState insertedValue, bool updateReplyTarget)
            {
                var ownerEntityId = insertedValue.OwnerEntityId;
                var targetEntityId = insertedValue.TargetId;
                if (ownerEntityId != Player.LocalEntityId && targetEntityId != Player.LocalEntityId && !SubscribedChannels.Contains(targetEntityId))
                {
                    return null;
                }

                if (BlockedPlayers.IsBlocked(ownerEntityId))
                {
                    return null;
                }

                ChatTarget target;
                if (targetEntityId == Player.LocalEntityId)
                {
                    if (updateReplyTarget)
                    {
                        PlayerToReply = new ChatTarget
                        {
                            entityId = ownerEntityId,
                            name = insertedValue.Username[(insertedValue.Username.IndexOf('/') + 1)..],
                            type = ChatTargetType.Player
                        };
                    }

                    target = new ChatTarget
                    {
                        entityId = ownerEntityId,
                        type = ChatTargetType.Player
                    };
                }
                else
                {
                    if (!AllTargets.TryGetValue(targetEntityId, out target))
                    {
                        target = new ChatTarget
                        {
                            entityId = targetEntityId,
                            type = SubscribedChannels.Contains(targetEntityId) ? ChatTargetType.Channel : ChatTargetType.Player
                        };
                    }
                }

                return new MessageData
                {
                    entityId = insertedValue.EntityId,
                    timestamp = DateTime.Now - TimeSpan.FromMilliseconds(ServerTime.CurrentTime - (long)insertedValue.Timestamp * 1000),
                    channel = ChatChannel.Global,
                    target = target,
                    authorEntityId = ownerEntityId,
                    authorUsername = insertedValue.CensoredUsername,
                    body = insertedValue.Text,
                    script = insertedValue.Script,
                    titleId = insertedValue.TitleId,
                };
            }
            private static void TargetedChatMessageState_OnUpdate(Global.EventContext context, Global.ChatMessageState oldValue, Global.ChatMessageState newValue)
            {
                var findIndex = AllMessages.FindIndex(m => m.entityId == newValue.EntityId);
                if (findIndex >= 0)
                {
                    // Debug.Log($"Updating message {oldValue.EntityId} from {oldValue.Text} -> {newValue.Text}");
                    var messageData = AllMessages[findIndex];
                    messageData.body = newValue.Text;
                    AllMessages[findIndex] = messageData;

                    if (PassFilters(messageData, UserPrefs.ChatTab0))
                    {
                        var tabIndex = TabMessages[0].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[0][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(0);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab1))
                    {
                        var tabIndex = TabMessages[1].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[1][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(1);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab2))
                    {
                        var tabIndex = TabMessages[2].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[2][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(2);
                        }
                    }
                }
            }
            private static void TargetedChatMessageState_OnDelete(Global.EventContext ctx, Global.ChatMessageState deletedValue) => Delete(deletedValue.EntityId);

            // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
            private static void DirectMessageState_OnInsert(Global.EventContext ctx, Global.DirectMessageState insertedValue)
            {
                if (ReadDirectMessage(insertedValue, true) is { } message) Add(message);
            }

            private static MessageData? ReadDirectMessage(Global.DirectMessageState insertedValue, bool updateReplyTarget)
            {
                var ownerEntityId = insertedValue.SenderEntityId;
                var targetEntityId = insertedValue.ReceiverEntityId;
                if (ownerEntityId != Player.LocalEntityId && targetEntityId != Player.LocalEntityId)
                {
                    return null;
                }

                if (BlockedPlayers.IsBlocked(ownerEntityId))
                {
                    return null;
                }

                ChatTarget target;
                if (targetEntityId == Player.LocalEntityId)
                {
                    if (ownerEntityId == 0)
                    {
                        target = new ChatTarget()
                        {
                            entityId = targetEntityId,
                            name = insertedValue.Username,
                            type = ChatTargetType.SystemBroadcast
                        };
                    }
                    else
                    {
                        if (updateReplyTarget)
                        {
                            PlayerToReply = new ChatTarget
                            {
                                entityId = ownerEntityId,
                                name = insertedValue.Username,
                                type = ChatTargetType.Player
                            };
                        }

                        target = new ChatTarget
                        {
                            entityId = ownerEntityId,
                            type = ChatTargetType.Player
                        };
                    }
                }
                else
                {
                    if (!AllTargets.TryGetValue(targetEntityId, out target))
                    {
                        target = new ChatTarget
                        {
                            entityId = targetEntityId,
                            type = ChatTargetType.Player
                        };
                    }
                }

                return new MessageData
                {
                    entityId = insertedValue.EntityId,
                    timestamp = DateTime.Now - TimeSpan.FromMilliseconds(ServerTime.CurrentTime - (long)insertedValue.Timestamp * 1000),
                    channel = ownerEntityId == 0 ? ChatChannel.System : ChatChannel.Global,
                    target = target,
                    authorEntityId = ownerEntityId,
                    authorUsername = insertedValue.CensoredUsername,
                    body = insertedValue.Text,
                    script = insertedValue.Script,
                    titleId = insertedValue.TitleId,
                };
            }
            // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
            private static void DirectMessageState_OnUpdate(Global.EventContext context, Global.DirectMessageState oldValue, Global.DirectMessageState newValue)
            {
                var findIndex = AllMessages.FindIndex(m => m.entityId == newValue.EntityId);
                if (findIndex >= 0)
                {
                    // Debug.Log($"Updating message {oldValue.EntityId} from {oldValue.Text} -> {newValue.Text}");
                    var messageData = AllMessages[findIndex];
                    messageData.body = newValue.Text;
                    AllMessages[findIndex] = messageData;
                    if (PassFilters(messageData, UserPrefs.ChatTab0))
                    {
                        var tabIndex = TabMessages[0].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[0][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(0);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab1))
                    {
                        var tabIndex = TabMessages[1].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[1][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(1);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab2))
                    {
                        var tabIndex = TabMessages[2].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[2][tabIndex] = messageData;
                            OnDirtyTab?.Invoke(2);
                        }
                    }
                }
            }
            // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs
            private static void DirectMessageState_OnDelete(Global.EventContext ctx, Global.DirectMessageState deletedValue) => Delete(deletedValue.EntityId);

            private static void MobileEntityState_OnUpdate(EventContext ctx, MobileEntityState oldValue, MobileEntityState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetLocationBasedState(newValue);
            }

            private static void SetLocationBasedState(MobileEntityState state)
            {
                if (state == null) return;

                var location = state.Location;
                LocalPlayerDimension = state.Dimension;
                LocalPlayerLocation = location.ParentLargeTile;
            }

            private static void OnExperienceGained(string skillName, int amount)
            {
                AddSystemChat($"You gained {{0}} {{1}} experience|~{amount}|~{skillName}");
            }
            private static void OnLevelUpNearby(SkillDesc skill, int level, Player player)
            {
                AddSystemChat($"{{0}} has reached level {{1}} in {{2}}!|~{I18N.DontLocalize(player.State.CensoredUsername)}|~{level}|~{skill.Name}");
            }
            private static void OnItemAcquired(string itemName, int amount)
            {
                AddSystemChat($"You extracted {{0}} {{1}}|~{amount}|~{itemName}");
            }
            private static void OnNPCDialogue(DialogueProps dialogue)
            {
                AddSystemChat(dialogue.speakerName, dialogue.text);
            }

            public static void AddSystemChat(string body) => AddSystemChat(null, body);
            private static void AddSystemChat(string username, string body) => Add(new MessageData
            {
                timestamp = DateTime.Now,
                channel = ChatChannel.System,
                authorUsername = username,
                body = body
            });

            private static void Add(MessageData messageData)
            {
                AllMessages.Add(messageData);
                if (PassFilters(messageData, UserPrefs.ChatTab0))
                {
                    TabMessages[0].Add(messageData);
                    OnDirtyTab?.Invoke(0);
                }
                if (PassFilters(messageData, UserPrefs.ChatTab1))
                {
                    TabMessages[1].Add(messageData);
                    OnDirtyTab?.Invoke(1);
                }
                if (PassFilters(messageData, UserPrefs.ChatTab2))
                {
                    TabMessages[2].Add(messageData);
                    OnDirtyTab?.Invoke(2);
                }
            }
            private static void Delete(ulong entityId)
            {
                var findIndex = AllMessages.FindIndex(m => m.entityId == entityId);
                if (findIndex >= 0)
                {
                    var messageData = AllMessages.ElementAt(findIndex);
                    AllMessages.RemoveAt(findIndex);
                    if (PassFilters(messageData, UserPrefs.ChatTab0))
                    {
                        var tabIndex = TabMessages[0].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[0].RemoveAt(tabIndex);
                            OnDirtyTab?.Invoke(0);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab1))
                    {
                        var tabIndex = TabMessages[1].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[1].RemoveAt(tabIndex);
                            OnDirtyTab?.Invoke(1);
                        }
                    }
                    if (PassFilters(messageData, UserPrefs.ChatTab2))
                    {
                        var tabIndex = TabMessages[2].FindIndex(a => a.entityId == messageData.entityId);
                        if (tabIndex >= 0)
                        {
                            TabMessages[2].RemoveAt(tabIndex);
                            OnDirtyTab?.Invoke(2);
                        }
                    }
                }
            }

            private static bool PassFilters(MessageData message, UserPrefChatTab chatTab)
            {
                if (message.target.type == ChatTargetType.SystemBroadcast)
                {
                    return true;
                }

                if (message.target.entityId > 0)
                {
                    if (message.target.type == ChatTargetType.Player)
                    {
                        return chatTab.Whisper.Value;
                    }

                    return SubscribedChannels.Contains(message.target.entityId) && chatTab.IsChannelEnabled(message.target.entityId);
                }

                return message.channel switch
                {
                    ChatChannel.Local => chatTab.Local.Value,
                    ChatChannel.Region => chatTab.General.Value,
                    ChatChannel.LookingForGroup => chatTab.LookingForGroup.Value,
                    ChatChannel.Trade => chatTab.Trade.Value,
                    ChatChannel.System => chatTab.System.Value,
                    _ => false
                };
            }

            [SapTarget]
            private static void SetChannels(ReadOnlyCollection<ChatChannelData> value)
            {
                SubscribedChannels.Clear();
                // Chat history can load before the channel names have been initialized.
                foreach (var permission in SpacetimeService.global.Db.ChatChannelPermissionState.PlayerEntityId.Filter(Player.LocalEntityId))
                {
                    if ((ChatChannelPermission)permission.Rank is ChatChannelPermission.Member or ChatChannelPermission.Officer or ChatChannelPermission.Owner)
                    {
                        SubscribedChannels.Add(permission.ChatChannelEntityId);
                    }
                }
                Channels.Clear();
                ChannelsByEntityId.Clear();
                foreach (var data in value)
                {
                    var entityId = data.entityId;
                    if (!SubscribedChannels.Contains(entityId)) continue;
                    if (!ChannelsByEntityId.TryAdd(entityId, Channels.Count)) continue;
                    var target = new ChatTarget
                    {
                        entityId = entityId,
                        name = data.name,
                        type = ChatTargetType.Channel
                    };
                    Channels.Add(target);
                    AllTargets[entityId] = target;
                }

                OnTargetsUpdate?.Invoke();
            }

            internal static void AddWhisperTarget(ulong entityId, string username)
            {
                if (!WhispersByEntityId.TryAdd(entityId, Whispers.Count)) return;

                var target = new ChatTarget
                {
                    entityId = entityId,
                    name = username,
                    type = ChatTargetType.Player
                };

                Whispers.Add(target);

                AllTargets[entityId] = target;

                OnTargetsUpdate?.Invoke();
            }
            internal static void InvalidateWhisperTarget(ulong entityId)
            {
                if (!WhispersByEntityId.Remove(entityId, out var index)) return;

                var lastEntityId = Whispers[^1].entityId;

                ListExtensions.RemoveAtSwapBack(Whispers, index);

                if (lastEntityId != entityId)
                {
                    WhispersByEntityId[lastEntityId] = index;
                }

                OnTargetsUpdate?.Invoke();
            }

            public static bool TryGetWhisperEntityId(string username, out ulong entityId) =>
                TryGetTargetEntityId(username, ChatTargetType.Player, out entityId);
            private static bool TryGetTargetEntityId(string name, ChatTargetType type, out ulong entityId)
            {
                foreach (var (_, target) in AllTargets)
                {
                    if (target.type == type && string.Equals(target.name, name, StringComparison.InvariantCultureIgnoreCase))
                    {
                        entityId = target.entityId;
                        return true;
                    }
                }
                entityId = 0;
                return false;
            }

            internal static bool TryGetTargetName(ulong entityId, out RishString name)
            {
                if (AllTargets.TryGetValue(entityId, out var target))
                {
                    name = target.name;
                    return true;
                }
                name = null;
                return false;
            }

            internal static void SaveTabChannel(int tabIndex, VisualChannelOptions value)
            {
                TabsChannel[tabIndex] = value;
            }
            internal static VisualChannelOptions GetTabChannel(int tabIndex) => TabsChannel.GetValueOrDefault(tabIndex, VisualChannelOptions.Local);
            internal static void SaveTabTarget(int tabIndex, ChatTarget value)
            {
                TabsTarget[tabIndex] = value;
            }
            internal static ChatTarget GetTabTarget(int tabIndex) => TabsTarget.GetValueOrDefault(tabIndex, default);
        }

        public struct MessageData
        {
            public ulong entityId;
            public DateTime timestamp;
            public ChatChannel channel;
            public ChatTarget target;
            public ulong authorEntityId;
            public RishString authorUsername;
            public RishString body;
            public Scripts? script;
            public int titleId;
        }

        public enum ChatTargetType { Player, Channel, SystemBroadcast }

        [RishValueType]
        public struct ChatTarget
        {
            public ulong entityId;
            public RishString name;
            public ChatTargetType type;
        }
    }
}
