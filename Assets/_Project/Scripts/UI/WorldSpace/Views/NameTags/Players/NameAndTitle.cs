using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class NameTags
    {
        public partial class NameAndTitle : RishElement<NameAndTitleProps, NameAndTitleState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += Sappy.PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.VaultState.OnUpdate += Sappy.VaultState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += Sappy.EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += Sappy.EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += Sappy.EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate += Sappy.EmpireRankState_OnUpdate;
                UIState.OnModalsStateChanged += Sappy.SetupVaultState;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= Sappy.PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.VaultState.OnUpdate -= Sappy.VaultState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= Sappy.EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= Sappy.EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= Sappy.EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate -= Sappy.EmpireRankState_OnUpdate;
                UIState.OnModalsStateChanged -= Sappy.SetupVaultState;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (Props.entityId == Player.LocalEntityId && !State.vaultOpen) return Element.Null;

                return VStack.Create(
                    className: new ClassName
                    {
                        "align-items-center",
                        "text-white",
                        "text-drop-shadow",
                        "mt-3"
                    },
                    gap: 1,
                    children: new Children
                    {
                        H6.Create(text: State.username, skipI18N: true),
                        State.title.IsEmpty
                            ? Element.Null
                            : P.Create(key: 1, style: new Style { color = State.titleColor }, text: State.title),
                        State.empire.IsEmpty
                            ? Element.Null
                            : P.Create(key: 2, text: State.empire)
                    });
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireRankState>.UpdateEventHandler))]
            private void EmpireRankState_OnUpdate(Global.EventContext context, Global.EmpireRankState oldRow, Global.EmpireRankState newRow)
            {
                if (newRow.EmpireEntityId == State.empireEntityId)
                {
                    Setup();
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerUsernameState>.UpdateEventHandler))]
            private void PlayerUsernameState_OnUpdate(EventContext dbEvent, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(newValue);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, VaultState>.UpdateEventHandler))]
            private void VaultState_OnUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                Setup(newValue);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
            private void EmpirePlayerDataState_OnDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupEmpire(null);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.UpdateEventHandler))]
            private void EmpirePlayerDataState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupEmpire(newValue);
            }

            [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
            private void EmpirePlayerDataState_OnInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupEmpire(insertedValue);
            }


            private void Setup()
            {
                Setup(PlayerUsernameState.Get(Props.entityId));
                Setup(VaultState.Get(Props.entityId));
                SetupEmpire(Global.EmpirePlayerDataState.Get(Props.entityId));
                SetupVaultState();
            }

            private void Setup(PlayerUsernameState state) => SetUsername(state?.CensoredUsername);

            private void Setup(VaultState state)
            {
                var activeTitle = state?.Collectibles.FirstOrDefault(x =>
                    x.Activated &&
                    x.CollectibleDefinition.CollectibleType == CollectibleType.Title);

                var titleDesc = CollectibleDesc.Get(activeTitle?.Id ?? 0);

                SetTitle(titleDesc?.Name);
                if (!ColorUtility.TryParseHtmlString(titleDesc?.Color, out var titleColor))
                {
                    titleColor = Color.white;
                }
                SetTitleColor(titleColor);
            }

            private void SetupEmpire(Global.EmpirePlayerDataState state)
            {
                var empire = string.Empty;
                ulong empireEntityId = 0;

                if (state != null)
                {
                    empireEntityId = state.EmpireEntityId;
                    var rankTitle = SpacetimeService.global.Db.EmpireRankState.EmpireRank.Filter((empireEntityId, state.Rank)).FirstOrDefault()?.Title;
                    var empireName = Global.EmpireState.Get(empireEntityId).Name;
                    empire = !string.IsNullOrEmpty(rankTitle) ? $"{{0}} of {{1}}|~{I18N.DontLocalize(rankTitle)}|~{I18N.DontLocalize(empireName)}" : I18N.DontLocalize(empireName);
                }
                SetEmpireEntityId(empireEntityId);
                SetEmpire(empire);
            }

            [SapTarget]
            private void SetupVaultState() => SetVaultOpen(UIState.IsOpen(ModalType.Vault));
        }

        [RishValueType]
        public struct NameAndTitleProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct NameAndTitleState
        {
            public RishString username;
            public RishString title;
            public RishString empire;
            public Color titleColor;
            public bool vaultOpen;
            public ulong empireEntityId;
        }
    }
}