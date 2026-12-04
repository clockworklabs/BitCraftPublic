using System;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class ContributionsPlayersRow : RishElement<ContributionsPlayersRowProps, ContributionsPlayersRowState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerNameUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerNameUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TableRow.Create(
                children: new Children
                {
                    P.Create(text: State.username, skipI18N: true),
                    P.Create(text: $"{State.donations}"),
                    P.Create(text: State.nobilityTimestamp.HasValue ? DateTimeOffset.FromUnixTimeMilliseconds((long)State.nobilityTimestamp.Value / 1000).Date.ToShortDateString() : string.Empty)
                });

            private void OnPlayerNameUpdate(EventContext dbEvent, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetUsername(newValue.CensoredUsername);
            }

            private void OnEmpirePlayerUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetDonations(newValue.DonatedShards + newValue.DonatedEmpireCurrency);
            }

            private void Setup()
            {
                if (PlayerState.TryGet(Props.entityId, out var playerState))
                {
                    SetUsername(playerState.CensoredUsername);
                }
                else
                {
                    QueryUsername();
                }
                if (Global.EmpirePlayerDataState.TryGet(Props.entityId, out var empirePlayerState))
                {
                    SetDonations(empirePlayerState.DonatedShards + empirePlayerState.DonatedEmpireCurrency);
                    if (empirePlayerState.Noble.HasValue)
                    {
                        SetNobilityTimestamp((ulong)empirePlayerState.Noble.Value.MicrosecondsSinceUnixEpoch);
                    }
                }
                else
                {
                    QueryShardsCountAndNobilityTimestamp();
                }
            }

            private async void QueryUsername()
            {
                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length == 0)
                {
                    Debug.LogError($"Did not find PlayerState with id {Props.entityId}");
                    return;
                }

                var playerState = results[0];

                SetUsername(playerState.CensoredUsername);
            }

            private async void QueryShardsCountAndNobilityTimestamp()
            {
                var results = await SpacetimeService.global.Db.EmpirePlayerDataState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length == 0)
                {
                    Debug.LogError($"Did not find EmpirePlayerDataState with id {Props.entityId}");
                    return;
                }

                var empirePlayerState = results[0];

                SetDonations(empirePlayerState.DonatedShards + empirePlayerState.DonatedEmpireCurrency);
                SetNobilityTimestamp((ulong)empirePlayerState.Noble.Value.MicrosecondsSinceUnixEpoch);
            }

            private void SetUsername(string v)
            {
                SetUsername((RishString)v);

                Props.onUsername?.Invoke(Props.entityId, v);
            }
        }

        [RishValueType]
        public struct ContributionsPlayersRowProps
        {
            public ulong entityId;

            [IgnoreComparison]
            public Action<ulong, string> onUsername;
        }

        [RishValueType]
        public struct ContributionsPlayersRowState
        {
            public RishString username;
            public uint donations;
            public ulong? nobilityTimestamp;

            [Default]
            private static ContributionsPlayersRowState Default => new()
            {
                username = "Unknown"
            };
        }
    }
}