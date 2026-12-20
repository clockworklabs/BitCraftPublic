using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class StorageModal
    {
        public partial class StorageLogList : RishElement<StorageLogListProps, StorageLogListState>, IMountingListener, IPropsListener
        {
            const int MAX_LOGS = 10;

            private SubscriptionHandle LogSubscription;

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.ProfanityFilter.ValueChanged += SetProfanityFilter;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.ProfanityFilter.ValueChanged -= SetProfanityFilter;

                SpacetimeService.conn.Db.StorageLogState.OnInsert -= StorageLogState_OnInsert;

                LogSubscription.Unsubscribe();
                LogSubscription = null;
            }

            void IPropsListener.PropsDidChange()
            {
                LogSubscription?.Unsubscribe();
                LogSubscription = SpacetimeService.conn.SubscriptionBuilder()
                    .OnError((_, e) => Log.Error($"Storage log subscription error => {e.Message}"))
                    .OnApplied(_ => SetupInitialLog())
                    .Subscribe(new string[] { $"SELECT * FROM storage_log_state WHERE object_entity_id={Props.entityId}" });

                SetLogs(Children.Null);
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return VScrollView.Create(
                    gap: 2,
                    style: new Style { height = 500 },
                    children: new Children { State.logs }
                );
            }

            private void SetupInitialLog()
            {
                SpacetimeService.conn.Db.StorageLogState.OnInsert += StorageLogState_OnInsert;

                var logs = SpacetimeService.conn.Db.StorageLogState.ObjectEntityId.Filter(Props.entityId).ToList();
                logs.Sort((a, b) => a.Id.CompareTo(b.Id));
                foreach (var log in logs.TakeLast(MAX_LOGS))
                {
                    AddLog(log);
                }
            }

            private void StorageLogState_OnInsert(EventContext context, ActionLogState row)
            {
                if (row.ObjectEntityId == Props.entityId)
                {
                    AddLog(row);
                }
            }

            private void AddLog(ActionLogState log)
            {
                var timestamp = log.Timestamp.ToStd().LocalDateTime;
                var name = SpacetimeService.conn.Db.PlayerUsernameState.EntityId.Find(log.SubjectEntityId)?.Username ?? log.SubjectName;
                var username = State.profanityFilter ? ProfanityFilter.Censor(name) : name;
                (var verb, ItemStack item) = log.Data switch
                {
                    ActionLogData.DepositItem v => ("deposited", v.DepositItem_),
                    ActionLogData.WithdrawItem v => ("withdrew", v.WithdrawItem_),
                    _ => throw new NotImplementedException(log.Data.GetType().ToString())

                };
                var text = $"[<style=monospace>{{0}}</style>] {{1}} {{2}} {{3}} {{4}}|~{TimeFormat.DateTime(timestamp)}|~{I18N.DontLocalize(username)}|~{verb}|~{item.Quantity}|~{item.Name}";
                using (ManagedContext.New())
                {
                    SetLogs(new Children
                    {
                        P.Create(text: text, enableRichText: true),
                        State.logs,
                    });
                }
            }
        }

        [RishValueType]
        public struct StorageLogListProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct StorageLogListState
        {
            public bool profanityFilter;
            public Children logs;
        }
    }
}