using System;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class CoOwnershipOverlay : RishElement<CoOwnershipOverlayProps, CoOwnershipOverlayState>, IMountingListener, IPropsListener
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
                    "align-items-center",
                    "text-center"
                },
                children: new Children
                {
                    H4.Create(text: Props.isRemove ? "Remove Co-Ownership" : "Give Co-Ownership"),
                    H6.Create(text: Props.isRemove
                        ? $"Remove co-ownership of {{0}} from {{1}}|~{I18N.DontLocalize(State.claimName)}|~{I18N.DontLocalize(State.username)}"
                        : $"Give co-ownership of {{0}} to {{1}}?|~{I18N.DontLocalize(State.claimName)}|~{I18N.DontLocalize(State.username)}"),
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
                                action: Confirm,
                                type: SmallButton.Type.Primary,
                                label: Props.isRemove ? "Remove" : "Give",
                                irreversible: true),
                            SmallButton.Create(
                                className: "flex-fill",
                                action: Cancel,
                                type: SmallButton.Type.Secondary,
                                label: "Cancel")
                        })
                });

            private void Confirm() => Props.confirmAction?.Invoke();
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

                var censoredName = results[0].CensoredUsername;

                SetupUsername(censoredName);
            }

            private void SetupClaimName(ClaimState state) => SetClaimName(state?.CensoredName);

            private void SetupUsername(string censoredUsername) => SetUsername(censoredUsername);
        }

        [RishValueType]
        public struct CoOwnershipOverlayProps
        {
            public ulong claimEntityId;
            public ulong entityId;

            public bool isRemove;

            [IgnoreComparison]
            public Action confirmAction;
            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct CoOwnershipOverlayState
        {
            public RishString claimName;
            public RishString username;
        }
    }
}