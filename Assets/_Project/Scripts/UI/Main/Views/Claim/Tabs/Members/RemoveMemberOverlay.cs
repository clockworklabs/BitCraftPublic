using System;
using System.Drawing;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class RemoveMemberOverlay : RishElement<RemoveMemberOverlayProps, RemoveMemberOverlayState>, IMountingListener, IPropsListener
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
                    H4.Create(text: "Remove Member"),
                    H6.Create(text: $"Remove {{0}} from {{1}}.|~{I18N.DontLocalize(State.username)}|~{I18N.DontLocalize(State.claimName)}"),
                    P.Create(text: $"This will revoke {{0}}’s ability to interact with any structures encompassed within the claim.|~{I18N.DontLocalize(State.username)}"),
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
                                label: $"Remove",
                                action: Confirm),
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Cancel)
                        })
                });

            private void Confirm()
            {
                RequestManager.Shared.ClaimRemoveMember(Props.claimEntityId, Props.entityId);

                Cancel();
            }

            private void Cancel() => Props.cancelAction?.Invoke();

            private void Setup()
            {
                SetupClaimName(ClaimState.Get(Props.claimEntityId));

                var nameState = SpacetimeService.conn.Db.PlayerUsernameState.EntityId.Find(Props.entityId);
                if (nameState != null)
                {
                    SetupUsername(nameState.CensoredUsername);
                }
                else
                {
                    QueryUsername();
                }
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
        public struct RemoveMemberOverlayProps
        {
            public ulong claimEntityId;
            public ulong entityId;

            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct RemoveMemberOverlayState
        {
            public RishString username;
            public RishString claimName;
        }
    }
}