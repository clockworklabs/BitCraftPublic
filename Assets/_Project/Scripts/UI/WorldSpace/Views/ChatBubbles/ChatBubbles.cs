using System;
using System.Collections.Generic;
using BitCraft.Internationalization;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using SpacetimeDB;
using UnityEngine;
using ChatMessageState = BitCraft.Spacetime.ChatMessageState;
using EventContext = BitCraft.Spacetime.EventContext;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ChatBubbles : RishElement<NoProps, ChatBubblesState>, IMountingListener
    {
        private const float DefaultDuration = 3;

        private static SapStem<MessageData> OnMessageStem { get; } = new();
        private static SapTargets<MessageData> OnMessage => OnMessageStem.Targets;

        private static SapStem<UpdateData> OnUpdateStem { get; } = new();
        private static SapTargets<UpdateData> OnUpdate => OnUpdateStem.Targets;

        private static SapStem<ulong> OnRemoveStem { get; } = new();
        private static SapTargets<ulong> OnRemove => OnRemoveStem.Targets;

        private static Dictionary<int, Transform> Transforms { get; } = new();

        private CountdownId DequeueCountdown { get; set; }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ChatMessageState.OnInsert += SappyGroup.ChatMessageState_OnInsert;
            SpacetimeService.global.Db.ChatMessageState.OnInsert += SappyGroup.GlobalChatMessageState_OnInsert;
            SpacetimeService.global.Db.DirectMessageState.OnInsert += SappyGroup.DirectMessageState_OnInsert; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs

            SpacetimeService.conn.Db.ChatMessageState.OnUpdate += SappyGroup.ChatMessageState_OnUpdate;
            SpacetimeService.global.Db.ChatMessageState.OnUpdate += SappyGroup.GlobalChatMessageState_OnUpdate;
            SpacetimeService.global.Db.DirectMessageState.OnUpdate += SappyGroup.DirectMessageState_OnUpdate;

            SpacetimeService.conn.Db.ChatMessageState.OnDelete += SappyGroup.ChatMessageState_OnDelete;
            SpacetimeService.global.Db.ChatMessageState.OnDelete += SappyGroup.GlobalChatMessageState_OnDelete;
            SpacetimeService.global.Db.DirectMessageState.OnDelete += SappyGroup.DirectMessageState_OnDelete;

            OnMessage.Add(Sappy.Show);
            OnUpdate.Add(Sappy.Update);
            OnRemove.Add(Sappy.Remove);
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ChatMessageState.OnInsert -= SappyGroup.ChatMessageState_OnInsert;
            SpacetimeService.global.Db.ChatMessageState.OnInsert -= SappyGroup.GlobalChatMessageState_OnInsert;
            SpacetimeService.global.Db.DirectMessageState.OnInsert -= SappyGroup.DirectMessageState_OnInsert; // TODO: We can get rid of this once we fix RLS (or use Views) and use ChatMessageState for DMs

            SpacetimeService.conn.Db.ChatMessageState.OnUpdate -= SappyGroup.ChatMessageState_OnUpdate;
            SpacetimeService.global.Db.ChatMessageState.OnUpdate -= SappyGroup.GlobalChatMessageState_OnUpdate;
            SpacetimeService.global.Db.DirectMessageState.OnUpdate -= SappyGroup.DirectMessageState_OnUpdate;

            SpacetimeService.conn.Db.ChatMessageState.OnDelete -= SappyGroup.ChatMessageState_OnDelete;
            SpacetimeService.global.Db.ChatMessageState.OnDelete -= SappyGroup.GlobalChatMessageState_OnDelete;
            SpacetimeService.global.Db.DirectMessageState.OnDelete -= SappyGroup.DirectMessageState_OnDelete;

            OnMessage.Remove(Sappy.Show);
            OnUpdate.Remove(Sappy.Update);
            OnRemove.Remove(Sappy.Remove);

            DequeueCountdown.Stop();
        }

        protected override Element Render()
        {
            var children = new Children();
            foreach (var data in State.datas)
            {
                children.Add(data.entityId > 0
                    ? PlayerBubble.Create(
                        key: data.key,
                        entityId: data.entityId,
                        message: data.message,
                        noAnimation: data.noAnimation)
                    : TransformBubble.Create(
                        key: data.key,
                        instanceId: data.instanceId,
                        message: data.message,
                        endTime: data.endTime,
                        noAnimation: data.noAnimation));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        public static void Show(Transform transform, string message, float duration = DefaultDuration)
        {
            var instanceId = transform.GetInstanceID();
            Transforms[instanceId] = transform;

            OnMessageStem.Send(new MessageData
            {
                instanceId = instanceId,
                message = message,
                duration = duration
            });
        }
        private static void Show(ulong entityId, string message, Scripts? script, float duration = DefaultDuration)
        {
            if (entityId != Player.LocalEntityId && BlockedPlayers.IsBlocked(entityId)) return;

            OnMessageStem.Send(new MessageData
            {
                entityId = entityId,
                message = $"<noparse>{message}</noparse>",
                script = script,
                duration = duration > 0 ? duration : DefaultDuration
            });
        }

        [SapTarget]
        private void Show(MessageData messageData)
        {
            var time = Time.time;
            var endTime = time + messageData.duration;
            var data = new BubbleData
            {
                key = State.datas.Count > 0 ? State.datas[^1].key + 1 : 1,
                entityId = messageData.entityId,
                instanceId = messageData.instanceId,
                message = messageData.message.value.InsertScript(messageData.script),
                endTime = endTime,
            };

            using (ManagedContext.New())
            {
                var datas = new RishList<BubbleData>();
                var index = -1;
                foreach (var other in State.datas)
                {
                    if (other.endTime <= time) continue;
                    if (other.entityId > 0 ? other.entityId == data.entityId : other.instanceId == data.instanceId) continue;
                    if (index < 0 && other.endTime > endTime)
                    {
                        index = datas.Count;
                        datas.Add(data);
                    }
                    datas.Add(other);
                }
                if (index < 0)
                {
                    datas.Add(data);
                }
                SetDatas(datas);

                if (datas.Count == 1 || index == 0)
                {
                    DequeueCountdown.Stop();
                    DequeueCountdown = DoMotion.Countdown(messageData.duration, Sappy.Dequeue);
                }
            }
        }

        private static void Update(ulong entityId, string message, Scripts? script)
        {
            if (entityId != Player.LocalEntityId && BlockedPlayers.IsBlocked(entityId)) return;

            OnUpdateStem.Send(new UpdateData
            {
                entityId = entityId,
                message = $"<noparse>{message}</noparse>",
                script = script,
            });
        }

        [SapTarget]
        private void Update(UpdateData updateData)
        {
            using (ManagedContext.New())
            {
                var datas = new RishList<BubbleData>();
                foreach (var other in State.datas)
                {
                    if (other.entityId > 0 && other.entityId == updateData.entityId)
                    {
                        datas.Add(new BubbleData
                        {
                            key = datas.Count > 0 ? datas[^1].key + 1 : (State.datas.Count > 0 ? State.datas[^1].key + 1 : 1),
                            entityId = other.entityId,
                            instanceId = other.instanceId,
                            message = updateData.message.value.InsertScript(updateData.script),
                            endTime = other.endTime,
                            noAnimation = true,
                        });
                    }
                    else
                    {
                        datas.Add(other);
                    }
                }
                SetDatas(datas);
            }
        }

        private static void SendRemove(ulong entityId) => OnRemoveStem.Send(entityId);

        [SapTarget]
        private void Remove(ulong entityId)
        {
            var time = Time.time;
            using (ManagedContext.New())
            {
                var datas = new RishList<BubbleData>();
                var wasFirst = State.datas.Count > 0 && State.datas[0].entityId == entityId;
                foreach (var other in State.datas)
                {
                    if (other.entityId > 0 && other.entityId == entityId) continue;
                    datas.Add(other);
                }

                if (wasFirst)
                {
                    DequeueCountdown.Stop();
                    if (datas.Count > 0)
                    {
                        DequeueCountdown = DoMotion.Countdown(datas[0].endTime - time, Sappy.Dequeue);
                    }
                }

                SetDatas(datas);
            }
        }

        [SapTarget]
        private void Dequeue()
        {
            var time = Time.time;
            using (ManagedContext.New())
            {
                var datas = new RishList<BubbleData>();
                for (int i = 1, n = State.datas.Count; i < n; i++)
                {
                    var data = State.datas[i];
                    if (data.endTime <= time) continue;
                    datas.Add(data);
                }

                if (datas.Count > 0)
                {
                    var nextEndTime = datas[0].endTime;
                    var duration = nextEndTime - time;
                    DequeueCountdown.Stop();
                    DequeueCountdown = DoMotion.Countdown(duration, Sappy.Dequeue);
                }

                SetDatas(datas);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, ChatMessageState>.RowEventHandler))]
        private static void ChatMessageState_OnInsert(EventContext context, ChatMessageState row) => Show(row.OwnerEntityId, row.CensoredText, row.Script);
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.ChatMessageState>.RowEventHandler))]
        private static void GlobalChatMessageState_OnInsert(Global.EventContext context, Global.ChatMessageState row) => Show(row.OwnerEntityId, row.CensoredText, row.Script);
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.DirectMessageState>.RowEventHandler))]
        private static void DirectMessageState_OnInsert(Global.EventContext context, Global.DirectMessageState row) => Show(row.SenderEntityId, row.CensoredText, row.Script);

        [SapTarget(typeof(RemoteTableHandle<EventContext, ChatMessageState>.UpdateEventHandler))]
        private static void ChatMessageState_OnUpdate(EventContext context, ChatMessageState oldRow, ChatMessageState newRow)
            => Update(newRow.OwnerEntityId, newRow.CensoredText, newRow.Script);
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.ChatMessageState>.UpdateEventHandler))]
        private static void GlobalChatMessageState_OnUpdate(Global.EventContext context, Global.ChatMessageState oldRow, Global.ChatMessageState newRow)
            => Update(newRow.OwnerEntityId, newRow.CensoredText, newRow.Script);
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.DirectMessageState>.UpdateEventHandler))]
        private static void DirectMessageState_OnUpdate(Global.EventContext context, Global.DirectMessageState oldRow, Global.DirectMessageState newRow)
            => Update(newRow.SenderEntityId, newRow.CensoredText, newRow.Script);

        [SapTarget(typeof(RemoteTableHandle<EventContext, ChatMessageState>.RowEventHandler))]
        private static void ChatMessageState_OnDelete(EventContext context, ChatMessageState row)
            => SendRemove(row.OwnerEntityId);
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.ChatMessageState>.RowEventHandler))]
        private static void GlobalChatMessageState_OnDelete(Global.EventContext context, Global.ChatMessageState row)
            => SendRemove(row.OwnerEntityId);
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.DirectMessageState>.RowEventHandler))]
        private static void DirectMessageState_OnDelete(Global.EventContext context, Global.DirectMessageState row)
            => SendRemove(row.SenderEntityId);

        public struct MessageData
        {
            public ulong entityId;
            public int instanceId;
            public RishString message;
            public Scripts? script;
            public float duration;
        }
        public struct UpdateData
        {
            public ulong entityId;
            public RishString message;
            public Scripts? script;
        }
        public struct BubbleData
        {
            public ulong key;
            public ulong entityId;
            public int instanceId;
            public RishString message;
            public float endTime;
            public bool noAnimation;
        }
    }

    [RishValueType]
    public struct ChatBubblesState
    {
        public RishList<ChatBubbles.BubbleData> datas;
    }
}