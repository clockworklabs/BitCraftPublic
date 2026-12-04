using System.Collections.Generic;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using System.Linq;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class EmpireEventNotification : RishElement<NoProps, EmpireEventNotificationState>, IMountingListener
    {
        private CountdownId TimerId { get; set; }

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.global.Db.EmpireNotificationState.OnInsert += EmpireNotificationState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerLogState.OnUpdate += EmpirePlayerLogState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.global.Db.EmpireNotificationState.OnInsert -= EmpireNotificationState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerLogState.OnUpdate -= EmpirePlayerLogState_OnUpdate;
            TimerId.Stop();
        }

        protected override Element Render()
        {
            if (State.text.IsEmpty) return Element.Null;

            return AbstractEventNotification.Create(
                icon: State.symbol,
                children: new Children
                {
                    H5.Create(text: State.subTitle, skipI18N: true),
                    H4.Create(text: State.title),
                    P.Create(text:  State.text)
                });
        }

        private void EmpireNotificationState_OnInsert(Global.EventContext dbEvent, Global.EmpireNotificationState insertedValue)
        {
            if (dbEvent == null || (dbEvent.Event is Event<Global.Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer is Global.Reducer.SignIn))
            {
                return;
            }

            var playerEmpireEntityId = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId)?.EmpireEntityId;
            if (insertedValue.EmpireEntityId != playerEmpireEntityId ||
                !EmpireNotificationUtilities.DisplayEmpireEventBannerNotification(insertedValue)) return;

            SetBannerText(insertedValue);
            ResetTimer();
        }

        private void EmpirePlayerLogState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerLogState oldValue, Global.EmpirePlayerLogState newValue)
        {
            if (dbEvent == null || (dbEvent.Event is Event<Global.Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer is Global.Reducer.SignIn))
            {
                return;
            }
            if (newValue.EntityId != Player.LocalEntityId) return;

            var notifications = SpacetimeService.global.Db.EmpireNotificationState.EmpireEntityId.Filter(newValue.EmpireEntityId)
                                                       .Where(n =>
                                                           n.EntityId > oldValue.LastViewed &&
                                                           EmpireNotificationUtilities.DisplayEmpireEventBannerNotification(n) &&
                                                           SpacetimeService.conn.Db.EmpireNotificationDesc.Iter().Where(en => (int)en.NotificationType == (int)n.NotificationType).FirstOrDefault().ShowOnLogin).ToList();
            notifications.Sort((n1, n2) => n1.EntityId.CompareTo(n2.EntityId));

            foreach (var notification in notifications)
            {
                SetBannerText(notification);
                ResetTimer();
            }
        }

        private void SetBannerText(Global.EmpireNotificationState notification)
        {
            var notificationType = notification.NotificationType;
            //var desc = SpacetimeService.conn.Db.EmpireNotificationDesc.Iter().Where(en => en.NotificationType == notificationType);
            var text = Global.EmpireNotificationState.GetText(notificationType, notification.TextReplacement);

            SetText(text);
            SetTitle(EmpireNotificationUtilities.GetTitleForNotification(notification));
            SetSubTitle(EmpireNotificationUtilities.GetSubTitleForNotification(notification));
            SetSymbol(EmpireNotificationUtilities.GetSymbolForNotification(notification));
        }

        private void ResetTimer()
        {
            TimerId.Stop();
            TimerId = DoMotion.Countdown(8, OnExpiration);  // DAB Note: TODO: Set duration as parameter
        }

        private void OnExpiration()
        {
            ResetState();
        }

        private static readonly HashSet<byte> EmpireNotificationsToIgnoreInBanner = new()
        {
            (byte)EmpireNotificationType.Donation,
            (byte)EmpireNotificationType.DonationByProxy,
        };
    }

    [RishValueType]
    public struct EmpireEventNotificationState
    {
        public RishString text;
        public RishString subTitle;
        public RishString symbol;
        public RishString title;
    }
}