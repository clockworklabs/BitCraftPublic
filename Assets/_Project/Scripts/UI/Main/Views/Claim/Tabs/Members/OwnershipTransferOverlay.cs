using System;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class OwnershipTransferOverlay : RishElement<OwnershipTransferOverlayProps, OwnershipTransferOverlayState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate += OnClaimDescriptionUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= OnClaimDescriptionUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                gap: 3,
                className: new ClassName
                {
                    "claim-overlay",
                    "align-items-center",
                    "text-center"
                },
                children: new Children
                {
                    H4.Create(text: "Transfer Claim Ownership"),
                    H6.Create(text: $"Transfer ownership of {{0}} to {{1}}?|~{I18N.DontLocalize(State.claimName)}|~{I18N.DontLocalize(State.username)}"),
                    P.Create(
                        className:"text-red",
                        text: $"This will revoke your owner status and permissions. {{0}}You will not be able to undo this action as a member.|~{(State.isEmpireCapital ? "The new owner will also be able to take control of the empire. ": string.Empty)}"),
                    P.Create(text: "You will maintain all other authorizations by default. However, the new owner will be able to manage your permissions once ownership is transferred."),
                    MemberContainer.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: Props.entityId,
                        contentGap: 3),
                    HStack.Create(
                        gap: 2,
                        className: "w-100",
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Primary,
                                label: $"Transfer",
                                action: Confirm,
                                irreversible: true),
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Cancel)
                        })
                });

            private void Confirm()
            {
                RequestManager.Shared.ClaimTransferOwnership(Props.claimEntityId, Props.entityId);

                Cancel();
            }

            private void Cancel() => Props.cancelAction?.Invoke();

            private void Setup()
            {
                var claimState = ClaimState.Get(Props.claimEntityId);
                SetupClaimName(claimState);

                var nameState = SpacetimeService.conn.Db.PlayerUsernameState.EntityId.Find(Props.entityId);
                if (nameState != null)
                {
                    SetupUsername(nameState.CensoredUsername);
                }
                else
                {
                    QueryUsername();
                }

                SetIsEmpireCapital(SpacetimeService.global.Db.EmpireState.CapitalBuildingEntityId.Find(claimState?.OwnerBuildingEntityId ?? 0) != null);
            }

            private void OnClaimDescriptionUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                SetupClaimName(newValue);
            }

            private void OnPlayerUpdate(EventContext dbEvent, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                SetupUsername(newValue.CensoredUsername);
            }

            private async void QueryUsername()
            {
                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length == 0)
                {
                    UnityEngine.Debug.LogError($"Did not find PlayerState with id {Props.entityId}");
                    return;
                }

                var censoredUsername = results[0].CensoredUsername;

                SetupUsername(censoredUsername);
            }

            private void SetupClaimName(ClaimState state) => SetClaimName(state?.CensoredName);

            private void SetupUsername(string censoredUsername) => SetUsername(censoredUsername);
        }

        [RishValueType]
        public struct OwnershipTransferOverlayProps
        {
            public ulong claimEntityId;
            public ulong entityId;

            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct OwnershipTransferOverlayState
        {
            public RishString claimName;
            public RishString username;
            public bool isEmpireCapital;
        }
    }
}