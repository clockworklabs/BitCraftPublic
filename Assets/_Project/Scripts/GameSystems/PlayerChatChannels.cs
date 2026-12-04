using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using BitCraft.Global;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft
{
    public static class PlayerChatChannels
    {
        private static SapStem<ReadOnlyCollection<ChatChannelData>> OnInvitesUpdateStem { get; } = new();
        public static SapTargets<ReadOnlyCollection<ChatChannelData>> OnInvitesUpdate => OnInvitesUpdateStem.Targets;

        private static SapStem<ReadOnlyCollection<ChatChannelData>> OnChannelsUpdateStem { get; } = new();
        public static SapTargets<ReadOnlyCollection<ChatChannelData>> OnChannelsUpdate => OnChannelsUpdateStem.Targets;

        private static List<ChatChannelData> Invites { get; } = new();
        private static ReadOnlyCollection<ChatChannelData> _invitesReadOnly;
        private static ReadOnlyCollection<ChatChannelData> InvitesReadOnly => _invitesReadOnly ??= Invites.AsReadOnly();

        private static List<ChatChannelData> Channels { get; } = new();
        private static ReadOnlyCollection<ChatChannelData> _channelsReadOnly;
        private static ReadOnlyCollection<ChatChannelData> ChannelsReadOnly => _channelsReadOnly ??= Channels.AsReadOnly();

        private static bool Subscribed { get; set; }

        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.onLoadingProgress += OnLoadingProgress;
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

            SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert += ChatChannelPermissionState_OnInsert;
            SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete += ChatChannelPermissionState_OnDelete;
            SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate += ChatChannelPermissionState_OnUpdate;
            SpacetimeService.global.Db.ChatChannelState.OnUpdate += ChatChannelState_OnUpdate;

            Init();
        }

        private static void Unsubscribe()
        {
            if (!Subscribed) return;

            Subscribed = false;

            SpacetimeService.global.Db.ChatChannelPermissionState.OnInsert -= ChatChannelPermissionState_OnInsert;
            SpacetimeService.global.Db.ChatChannelPermissionState.OnDelete -= ChatChannelPermissionState_OnDelete;
            SpacetimeService.global.Db.ChatChannelPermissionState.OnUpdate -= ChatChannelPermissionState_OnUpdate;
            SpacetimeService.global.Db.ChatChannelState.OnUpdate -= ChatChannelState_OnUpdate;
        }

        private static void Init()
        {
            foreach (var state in SpacetimeService.global.Db.ChatChannelPermissionState.Iter())
            {
                Add(state);
            }
        }

        public static ReadOnlyCollection<ChatChannelData> GetInvites() => InvitesReadOnly;
        public static ReadOnlyCollection<ChatChannelData> GetChannels() => ChannelsReadOnly;

        private static void ChatChannelPermissionState_OnInsert(EventContext context, ChatChannelPermissionState row) => Add(row);
        private static void ChatChannelPermissionState_OnDelete(EventContext context, ChatChannelPermissionState row) => Remove(row);
        private static void ChatChannelPermissionState_OnUpdate(EventContext context, ChatChannelPermissionState oldRow, ChatChannelPermissionState newRow)
        {
            Remove(oldRow);
            Add(newRow);
        }

        private static void ChatChannelState_OnUpdate(EventContext context, ChatChannelState oldRow, ChatChannelState newRow)
        {
            if (string.Equals(oldRow.LowercaseName, newRow.LowercaseName, StringComparison.InvariantCulture)) return;

            var entityId = newRow.EntityId;
            var index = Invites.FindIndex(d => d.entityId == entityId);
            if (index >= 0)
            {
                var data = Invites[index];
                data.name = newRow.Name;
                Invites[index] = data;

                Invites.Sort();

                OnInvitesUpdateStem.Send(InvitesReadOnly);
            }
            else
            {
                index = Channels.FindIndex(d => d.entityId == entityId);
                if (index >= 0)
                {
                    var data = Channels[index];
                    data.name = newRow.Name;
                    Channels[index] = data;

                    Channels.Sort();

                    OnChannelsUpdateStem.Send(ChannelsReadOnly);
                }
            }
        }

        private static async void Add(ChatChannelPermissionState permission)
        {
            if (permission.PlayerEntityId != Player.LocalEntityId) return;

            var rank = (ChatChannelPermission)permission.Rank;
            if (rank is ChatChannelPermission.Banned) return;

            var entityId = permission.ChatChannelEntityId;
            var chatChannel = SpacetimeService.global.Db.ChatChannelState.EntityId.Find(entityId);
            if (chatChannel == null)
            {
                var results = await SpacetimeService.global.Db.ChatChannelState.RemoteQuery($"WHERE entity_id = {entityId}");
                chatChannel = results.Length > 0 ? results[0] : null;
            }

            if (chatChannel == null) return;

            var data = new ChatChannelData
            {
                entityId = entityId,
                name = chatChannel.Name,
                rank = rank
            };
            if (rank == ChatChannelPermission.PendingInvitation)
            {
                AddInvite(data);
            }
            else
            {
                AddChannel(data);
            }
        }

        private static void Remove(ChatChannelPermissionState permission)
        {
            if (permission.PlayerEntityId != Player.LocalEntityId) return;

            var entityId = permission.ChatChannelEntityId;
            var rank = (ChatChannelPermission)permission.Rank;

            if (rank == ChatChannelPermission.PendingInvitation)
            {
                RemoveInvite(entityId);
            }
            else
            {
                RemoveChannel(entityId);
            }
        }

        private static bool AddInvite(ChatChannelData data)
        {
            if (Invites.Any(d => d.entityId == data.entityId)) return false;

            Invites.Add(data);
            Invites.Sort();

            OnInvitesUpdateStem.Send(InvitesReadOnly);

            return true;
        }
        private static bool AddChannel(ChatChannelData data)
        {
            if (Channels.Any(d => d.entityId == data.entityId)) return false;

            Channels.Add(data);
            Channels.Sort();

            OnChannelsUpdateStem.Send(ChannelsReadOnly);

            return true;
        }

        private static bool RemoveInvite(ulong entityId)
        {
            var index = Invites.FindIndex(d => d.entityId == entityId);
            if (index < 0) return false;

            Invites.RemoveAt(index);

            OnInvitesUpdateStem.Send(InvitesReadOnly);

            return true;
        }
        private static bool RemoveChannel(ulong entityId)
        {
            var index = Channels.FindIndex(d => d.entityId == entityId);
            if (index < 0) return false;

            Channels.RemoveAt(index);

            OnChannelsUpdateStem.Send(ChannelsReadOnly);

            return true;
        }
    }

    public struct ChatChannelData : IComparable<ChatChannelData>
    {
        public ulong entityId;
        public RishString name;
        public ChatChannelPermission rank;

        public ChatChannelData(ChatChannelData other)
        {
            entityId = other.entityId;
            name = other.name;
            rank = other.rank;
        }

        public int CompareTo(ChatChannelData other) => rank != other.rank
            ? other.rank.CompareTo(rank)
            : string.Compare(name, other.name, StringComparison.InvariantCultureIgnoreCase);
    }
}