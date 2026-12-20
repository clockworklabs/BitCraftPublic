using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class PlayerTarget : RishElement<PlayerTargetProps, PlayerTargetState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerUsernameUpdate;
                SpacetimeService.conn.Db.HealthState.OnUpdate += OnHealthUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate += OnCharacterStatsUpdate;
                SpacetimeService.conn.Db.VaultState.OnUpdate += OnVaultUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += OnEmpirePlayerDataInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += OnEmpirePlayerDataDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerDataUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate += OnEmpireUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerUsernameUpdate;
                SpacetimeService.conn.Db.HealthState.OnUpdate -= OnHealthUpdate;
                SpacetimeService.conn.Db.CharacterStatsState.OnUpdate -= OnCharacterStatsUpdate;
                SpacetimeService.conn.Db.VaultState.OnUpdate -= OnVaultUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= OnEmpirePlayerDataInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= OnEmpirePlayerDataDelete;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataUpdate;
                SpacetimeService.global.Db.EmpireState.OnUpdate -= OnEmpireUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(PlayerUsernameState.Get(Props.entityId));
                Setup(HealthState.Get(Props.entityId));
                Setup(CharacterStatsState.Get(Props.entityId));
                Setup(VaultState.Get(Props.entityId));
                Setup(Global.EmpirePlayerDataState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => AbstractTarget.Create(
                entityId: Props.entityId,
                portrait: Div.Create(
                    className: "p-1",
                    children: new Children
                    {
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                "tint-paper"
                            },
                            spriteAddress: "UI/target-portrait-player-container"),
                        Portrait.Create(type: Portrait.Type.NonClaimMember, playerEntityId: Props.entityId)
                    }),
                name: State.username,
                progressBar: HealthProgressBar.Create(value: State.health, total: State.maxHealth),
                primaryInfo: State.title,
                secondaryInfo1: State.empireEntityId > 0
                    ? new PropertyProps
                    {
                        text = $"{{0}} of {{1}}|~{State.empireTitle}|~{State.empireName}"
                    }
                    : default,
                buffsEntityId: Props.entityId);

            private void OnPlayerUsernameUpdate(EventContext ctx, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void OnHealthUpdate(EventContext ctx, HealthState oldValue, HealthState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void OnCharacterStatsUpdate(EventContext ctx, CharacterStatsState oldValue, CharacterStatsState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void OnVaultUpdate(EventContext ctx, VaultState oldValue, VaultState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(newValue);
            }

            private void OnEmpirePlayerDataInsert(Global.EventContext ctx, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(insertedValue);
            }
            private void OnEmpirePlayerDataDelete(Global.EventContext ctx, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup((Global.EmpirePlayerDataState)null);
            }
            private void OnEmpirePlayerDataUpdate(Global.EventContext ctx, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(newValue);
            }
            private void OnEmpireUpdate(Global.EventContext ctx, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId != State.empireEntityId)
                {
                    return;
                }

                Setup(newValue);
            }

            private void Setup(PlayerUsernameState state) => SetUsername(state?.Username);
            private void Setup(HealthState state) => SetHealth(Mathf.CeilToInt(state?.Health ?? 0));
            private void Setup(CharacterStatsState state) => SetMaxHealth(Mathf.CeilToInt(state?.GetStat(CharacterStatType.MaxHealth) ?? 0));
            private void Setup(VaultState state)
            {
                var activeTitle = state?.Collectibles.FirstOrDefault(x =>
                    x.Activated &&
                    x.CollectibleDefinition.CollectibleType == CollectibleType.Title);

                var titleDesc = CollectibleDesc.Get(activeTitle?.Id ?? 0);

                SetTitle(titleDesc?.Name);
            }
            private void Setup(Global.EmpirePlayerDataState state)
            {
                var empireEntityId = state?.EmpireEntityId ?? 0;

                SetEmpireEntityId(empireEntityId);
                SetEmpireTitle(SpacetimeService.global.Db.EmpireRankState.EmpireRank.Filter((empireEntityId, state?.Rank ?? byte.MaxValue)).FirstOrDefault()?.Title);
                Setup(Global.EmpireState.Get(empireEntityId));
            }
            private void Setup(Global.EmpireState state) => SetEmpireName(state?.Name);
        }

        [RishValueType]
        public struct PlayerTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct PlayerTargetState
        {
            public RishString username;
            public int health;
            public int maxHealth;
            public RishString title;
            public ulong empireEntityId;
            public RishString empireName;
            public RishString empireTitle;
        }
    }
}