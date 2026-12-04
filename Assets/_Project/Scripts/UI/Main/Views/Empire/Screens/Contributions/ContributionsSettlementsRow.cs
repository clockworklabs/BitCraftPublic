using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsSettlementsRow : RishElement<ContributionsSettlementsRowProps, ContributionsSettlementsRowState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate += OnSettlementUpdate;
                SpacetimeService.conn.Db.ClaimState.OnUpdate += OnClaimUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerNameUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireSettlementState.OnUpdate -= OnSettlementUpdate;
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= OnClaimUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerNameUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TableRow.Create(
                children: new Children
                {
                    P.Create(text: State.claimName, skipI18N: true),
                    P.Create(text: State.ownerUsername, skipI18N: true),
                    P.Create(text: $"{State.donations}"),
                    P.Create(text: $"{State.recruitsCount}")
                });

            private void OnSettlementUpdate(Global.EventContext dbEvent, Global.EmpireSettlementState oldValue, Global.EmpireSettlementState newValue)
            {
                if (newValue.BuildingEntityId != State.claimEntityId)
                {
                    return;
                }

                SetDonations(newValue.MembersDonations);
            }


            private void OnClaimUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            {
                if (newValue.EntityId != State.claimEntityId)
                {
                    return;
                }

                SetClaimName(newValue.CensoredName);
            }

            private void OnPlayerNameUpdate(EventContext dbEvent, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != State.ownerEntityId)
                {
                    return;
                }

                SetOwnerUsername(newValue.CensoredUsername);
            }

            private void Setup()
            {
                var settlement = SpacetimeService.global.Db.EmpireSettlementState.BuildingEntityId.Find(Props.entityId);
                if (settlement != null)
                {
                    SetDonations(settlement.MembersDonations);
                }
                else
                {
                    QuerySettlement();
                }

                if (ClaimState.TryGetByOwnerBuilding(Props.entityId, out var claim))
                {
                    Setup(claim);
                }
                else
                {
                    QueryClaim();
                }
            }

            private async void QuerySettlement()
            {
                var results = await SpacetimeService.global.Db.EmpireSettlementState.RemoteQuery($"WHERE entity_id = '{Props.entityId}'");
                if (results.Length == 0)
                {
                    Debug.LogError($"Did not find EmpireSettlementState with entity_id {Props.entityId}");
                    return;
                }

                var result = results[0];

                SetDonations(result.MembersDonations);
            }

            private async void QueryClaim()
            {
                var results = await SpacetimeService.conn.Db.ClaimState.RemoteQuery($"WHERE owner_building_entity_id = '{Props.entityId}'");
                if (results.Length == 0)
                {
                    Debug.LogError($"Did not find ClaimState with owner_building_entity_id {Props.entityId}");
                    return;
                }

                Setup(results[0]);
            }

            private void Setup(ClaimState claimState)
            {
                SetClaimEntityId(claimState.EntityId);
                SetClaimName(claimState.CensoredName);

                SetRecruitsCount(claimState.Members.Count());

                var ownerEntityId = claimState.OwnerPlayerEntityId;
                SetOwnerEntityId(ownerEntityId);
                if (PlayerState.TryGet(ownerEntityId, out var playerState))
                {
                    SetOwnerUsername(playerState.CensoredUsername);
                }
                else
                {
                    QueryOwnerUsername(ownerEntityId);
                }
            }

            private async void QueryOwnerUsername(ulong entityId)
            {
                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = '{entityId}'");
                if (results.Length == 0)
                {
                    Debug.LogError($"Did not find PlayerState with id {entityId}");
                    return;
                }

                var playerState = results[0];

                SetOwnerUsername(playerState.CensoredUsername);
            }

            private void SetClaimName(string v)
            {
                SetClaimName((RishString)v);

                Props.onName?.Invoke(Props.entityId, v);
            }

            private void SetOwnerUsername(string v)
            {
                SetOwnerUsername((RishString)v);

                Props.onOwnerUsername?.Invoke(Props.entityId, v);
            }
        }

        [RishValueType]
        public struct ContributionsSettlementsRowProps
        {
            public ulong entityId;

            [IgnoreComparison]
            public Action<ulong, string> onName;
            [IgnoreComparison]
            public Action<ulong, string> onOwnerUsername;
        }

        [RishValueType]
        public struct ContributionsSettlementsRowState
        {
            public ulong claimEntityId;
            public RishString claimName;
            public ulong ownerEntityId;
            public RishString ownerUsername;
            public uint donations;
            public int recruitsCount;

            [Default]
            private static ContributionsSettlementsRowState Default => new()
            {
                claimName = "Unknown",
                ownerUsername = "Unknown"
            };
        }
    }
}