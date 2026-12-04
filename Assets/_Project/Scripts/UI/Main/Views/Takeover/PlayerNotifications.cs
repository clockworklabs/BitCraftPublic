using System.Collections.Generic;
using BitCraft.Global;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public abstract class PlayerNotifications
    {
        private static HashSet<ulong> Set { get; } = new();

        [RuntimeInitializeOnLoadMethod]
        private static void RuntimeInitializeOnLoad()
        {
            GameInitializer.OnFullyInitialized += Init;
        }

        public static void Init()
        {
            SpacetimeService.global.Db.PlayerDeveloperNotificationState.OnInsert += PlayerDeveloperNotificationState_OnInsert;
            SpacetimeService.global.Db.PlayerDeveloperNotificationState.OnUpdate += PlayerDeveloperNotificationState_OnUpdate;
            SpacetimeService.global.Db.PlayerDeveloperNotificationState.OnDelete += PlayerDeveloperNotificationState_OnDelete;

            foreach (var notification in SpacetimeService.global.Db.PlayerDeveloperNotificationState.Iter())
            {
                Add(notification);
            }
        }

        private static void PlayerDeveloperNotificationState_OnInsert(Global.EventContext context, Global.PlayerDeveloperNotificationState row)
        {
            Add(row);
        }

        private static void PlayerDeveloperNotificationState_OnDelete(Global.EventContext context, Global.PlayerDeveloperNotificationState row)
        {
            Remove(row);
        }

        private static void PlayerDeveloperNotificationState_OnUpdate(Global.EventContext context, Global.PlayerDeveloperNotificationState oldRow, Global.PlayerDeveloperNotificationState newRow)
        {
            Add(newRow);
        }

        private static void Add(PlayerDeveloperNotificationState notificationState)
        {
            if (!Set.Add(notificationState.EntityId))
            {
                return;
            }

            ShowTakeoverForNotification(notificationState);
        }

        private static void ShowTakeoverForNotification(PlayerDeveloperNotificationState notificationState)
        {
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new Takeover
                {
                    title = "Player Notification",
                    showSubmit = true,
                    submitAction = () => DismissGlobalNotification(notificationState),
                    showCancel = false,
                    submitText = "Okay",
                    critical = true,
                    content = VStack.Create(
                        gap: 3,
                        className: "align-items-center",
                        children: new Children()
                        {
                            H5.Create(text: notificationState.Title),
                            P.Create(className: "text-center", text: notificationState.Message, enableRichText: true),
                        })
                });
            }
        }

        private static void Remove(PlayerDeveloperNotificationState notificationState)
        {
            var entityId = notificationState.EntityId;
            Set.Remove(entityId);
        }

        private static void DismissGlobalNotification(PlayerDeveloperNotificationState notificationState)
        {
            SpacetimeService.global.Reducers.PlayerDismissNotification();
            Remove(notificationState);
        }
    }
}