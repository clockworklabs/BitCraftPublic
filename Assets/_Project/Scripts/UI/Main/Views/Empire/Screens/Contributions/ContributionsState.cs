using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public static class ContributionsState
        {
            public static event Action OnContributionsUpdate;
            public static event Action OnPlayersUpdate;
            public static event Action OnSettlementsUpdate;

            private static ulong EmpireId { get; set; }

            private static List<ContributionInfo> Contributions { get; } = new();
            private static List<PlayerContributionsInfo> Players { get; } = new();
            private static List<SettlementContributionsInfo> Settlements { get; } = new();

            public static void Load(ulong empireId)
            {
                EmpireId = empireId;

                SpacetimeService.global.Db.EmpireNotificationState.OnInsert += OnNotificationInsert;
                SpacetimeService.global.Db.EmpireNotificationState.OnDelete += OnNotificationDelete;

                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += OnPlayerInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += OnPlayerDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnPlayerUpdate;

                SpacetimeService.global.Db.EmpireSettlementState.OnInsert += OnSettlementInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnDelete += OnSettlementDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate += OnSettlementUpdate;

                LoadContributions();
                LoadPlayers();
                LoadSettlements();
            }

            public static void Dispose()
            {
                EmpireId = 0;

                SpacetimeService.global.Db.EmpireNotificationState.OnInsert -= OnNotificationInsert;
                SpacetimeService.global.Db.EmpireNotificationState.OnDelete -= OnNotificationDelete;

                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= OnPlayerInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= OnPlayerDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnPlayerUpdate;

                SpacetimeService.global.Db.EmpireSettlementState.OnInsert -= OnSettlementInsert;
                SpacetimeService.global.Db.EmpireSettlementState.OnDelete -= OnSettlementDelete;
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= OnSettlementUpdate;

                Contributions.Clear();
                Players.Clear();
                Settlements.Clear();
            }

            public static int GetContributionsCount() => Contributions.Count;
            public static ContributionInfo GetContribution(int index) => Contributions[index];

            public static int GetPlayersCount() => Players.Count;
            public static PlayerContributionsInfo GetPlayer(int index) => Players[index];

            public static int GetSettlementsCount() => Settlements.Count;
            public static SettlementContributionsInfo GetSettlement(int index) => Settlements[index];

            private static void LoadContributions()
            {
                Contributions.Clear();

                var allNotifications = SpacetimeService.global.Db.EmpireNotificationState.EmpireEntityId.Filter(EmpireId).ToList();
                allNotifications.Sort((a, b) => b.Timestamp.CompareTo(a.Timestamp));
                foreach (var notificationState in allNotifications)
                {
                    if (!IsContribution(notificationState))
                    {
                        continue;
                    }

                    InsertContribution(new ContributionInfo(notificationState));
                }
            }

            private static void OnNotificationInsert(Global.EventContext dbEvent, Global.EmpireNotificationState insertedValue)
            {
                if (!IsContribution(insertedValue))
                {
                    return;
                }

                InsertContribution(new ContributionInfo(insertedValue), 0);
            }

            private static void OnNotificationDelete(Global.EventContext dbEvent, Global.EmpireNotificationState deletedValue)
            {
                if (!IsContribution(deletedValue))
                {
                    return;
                }

                DeleteContribution(deletedValue.EntityId);
            }

            private static void InsertContribution(ContributionInfo info, int index = -1)
            {
                if (index < 0)
                {
                    Contributions.Add(info);
                }
                else
                {
                    Contributions.Insert(index, info);
                }

                OnContributionsUpdate?.Invoke();
            }

            private static void DeleteContribution(ulong entityId)
            {
                var index = Contributions.FindIndex(info => info.id == entityId);
                if (index <= 0)
                {
                    return;
                }

                Contributions.RemoveAt(index);

                OnContributionsUpdate?.Invoke();
            }

            private static bool IsContribution(Global.EmpireNotificationState notificationState) => notificationState.EmpireEntityId == EmpireId &&
                (notificationState.NotificationType == Global.EmpireNotificationType.Donation || notificationState.NotificationType == Global.EmpireNotificationType.DonationByProxy);

            private static void LoadPlayers()
            {
                Players.Clear();

                var allPlayerData = SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(EmpireId).ToList();
                allPlayerData.Sort((a, b) => b.DonatedShards.CompareTo(a.DonatedShards));
                foreach (var playerData in allPlayerData)
                {
                    Players.Add(new PlayerContributionsInfo(playerData));
                }

                SortPlayers();
            }

            private static async void LoadSettlements()
            {
                Settlements.Clear();

                var alignedSettlementsRes = await SpacetimeService.global.Db.EmpireSettlementState.RemoteQuery($"WHERE empire_entity_id = {EmpireId}");

                var alignedSettlements = alignedSettlementsRes.ToList();

                alignedSettlements.Sort((a, b) => b.MembersDonations.CompareTo(a.MembersDonations));
                foreach (var settlement in alignedSettlements)
                {
                    Settlements.Add(new SettlementContributionsInfo(settlement));
                }

                SortSettlements();
            }

            private static void OnPlayerInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EmpireEntityId != EmpireId)
                {
                    return;
                }

                InsertPlayer(new PlayerContributionsInfo(insertedValue));
            }

            private static void OnPlayerDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EmpireEntityId != EmpireId)
                {
                    return;
                }

                DeletePlayer(deletedValue.EntityId);
            }

            private static void OnPlayerUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (oldValue.EmpireEntityId != newValue.EmpireEntityId)
                {
                    if (newValue.EmpireEntityId == EmpireId)
                    {
                        InsertPlayer(new PlayerContributionsInfo(newValue));
                    }
                    else if (oldValue.EmpireEntityId == EmpireId)
                    {
                        DeletePlayer(oldValue.EntityId);
                    }
                }
                else if (newValue.EmpireEntityId == EmpireId && oldValue.DonatedShards != newValue.DonatedShards)
                {
                    UpdatePlayer(new PlayerContributionsInfo(newValue));
                }
            }

            private static void InsertPlayer(PlayerContributionsInfo info)
            {
                Players.Add(info);

                SortPlayers();
            }

            private static void UpdatePlayer(PlayerContributionsInfo info)
            {
                var index = Players.FindIndex(other => other.playerEntityId == info.playerEntityId);
                if (index <= 0)
                {
                    return;
                }

                Players[index] = info;

                SortPlayers();
            }

            private static void DeletePlayer(ulong entityId)
            {
                var index = Players.FindIndex(info => info.playerEntityId == entityId);
                if (index <= 0)
                {
                    return;
                }

                Players.RemoveAt(index);

                OnPlayersUpdate?.Invoke();
            }

            private static void SortPlayers()
            {
                Players.Sort((a, b) => b.donations.CompareTo(a.donations));

                OnPlayersUpdate?.Invoke();
            }

            private static void OnSettlementInsert(Global.EventContext dbEvent, Global.EmpireSettlementState insertedValue)
            {
                if (!IsSettlement(insertedValue))
                {
                    return;
                }

                InsertSettlement(new SettlementContributionsInfo(insertedValue));
            }

            private static void OnSettlementDelete(Global.EventContext dbEvent, Global.EmpireSettlementState deletedValue)
            {
                if (!IsSettlement(deletedValue))
                {
                    return;
                }

                DeletePlayer(deletedValue.BuildingEntityId);
            }

            private static void OnSettlementUpdate(Global.EventContext dbEvent, Global.EmpireSettlementState oldValue, Global.EmpireSettlementState newValue)
            {
                if (oldValue.EmpireEntityId != newValue.EmpireEntityId)
                {
                    if (IsSettlement(newValue))
                    {
                        InsertSettlement(new SettlementContributionsInfo(newValue));
                    }
                    else if (IsSettlement(oldValue))
                    {
                        DeleteSettlement(oldValue.BuildingEntityId);
                    }
                }
                else if (IsSettlement(newValue) && oldValue.MembersDonations != newValue.MembersDonations)
                {
                    SortSettlements();
                }
            }

            private static void InsertSettlement(SettlementContributionsInfo info)
            {
                Settlements.Add(info);

                SortSettlements();
            }

            private static void DeleteSettlement(ulong entityId)
            {
                var index = Settlements.FindIndex(info => info.settlementEntityId == entityId);
                if (index <= 0)
                {
                    return;
                }

                Settlements.RemoveAt(index);

                OnSettlementsUpdate?.Invoke();
            }

            private static void SortSettlements()
            {
                Settlements.Sort((a, b) => b.donations.CompareTo(a.donations));

                OnSettlementsUpdate?.Invoke();
            }

            private static bool IsSettlement(Global.EmpireSettlementState settlement) => settlement.EmpireEntityId == EmpireId;
        }

        public struct ContributionInfo
        {
            public ulong id;
            public long timestamp;
            public RishString username;
            public int donations;
            public RishString payer;

            public bool isGift => username != payer;

            public ContributionInfo(Global.EmpireNotificationState state)
            {
                id = state.EntityId;
                timestamp = (long)state.Timestamp * 1000;
                username = state.TextReplacement[0];
                donations = int.Parse(state.TextReplacement[1]);
                payer = state.NotificationType == Global.EmpireNotificationType.Donation ? state.TextReplacement[0] : state.TextReplacement[2];
            }
        }
        public struct PlayerContributionsInfo
        {
            public ulong playerEntityId;
            public uint donations;

            public PlayerContributionsInfo(Global.EmpirePlayerDataState state)
            {
                playerEntityId = state.EntityId;
                donations = state.DonatedShards + state.DonatedEmpireCurrency;
            }
        }
        public struct SettlementContributionsInfo
        {
            public ulong settlementEntityId;
            public uint donations;

            public SettlementContributionsInfo(Global.EmpireSettlementState state)
            {
                settlementEntityId = state.BuildingEntityId;
                donations = state.MembersDonations;
            }
        }
    }
}