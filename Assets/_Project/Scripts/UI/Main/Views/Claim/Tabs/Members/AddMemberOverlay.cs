using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class AddMemberOverlay : RishElement<AddMemberOverlayProps, AddMemberOverlayState>, IMountingListener
        {
            private CountdownId SearchCountdown { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                SearchCountdown.Stop();
            }

            protected override Element Render()
            {
                var valid = State is { entityId: > 0, alreadyMember: false };
                var notFound = State is { searched: true, username: { IsEmpty: false } };

                return VStack.Create(
                    gap: 3,
                    className: new ClassName
                    {
                        "claim-overlay",
                        "align-items-center",
                        "text-center"
                    },
                    children: new Children
                    {
                        H4.Create(text: "Add Claim Member"),
                        P.Create(text: "Search for a player by name and choose which authorizations to grant them."),
                        Div.Create(
                            className: "w-100",
                            children: TextInput.Create(
                                value: State.username,
                                autoFocus: true,
                                onChange: OnSearch,
                                invalid: !valid && State is { searched: true, username: { IsEmpty: false } },
                                updateOnEveryKeystroke: true)),
                        valid
                            ? MemberContainer.Create(
                                claimEntityId: Props.claimEntityId,
                                entityId: State.entityId,
                                content: PermissionsToggles.Create(
                                    permissions: State.permissions,
                                    togglePermissionAction: SetMemberPermission),
                                contentGap: 3)
                            : notFound || State.alreadyMember
                                ? P.Create(className: "text-red", text: State.alreadyMember ? $"{{0}} is already a member of this claim.|~{State.username}" : $"No user named '{{0}}' found.|~{State.username}")
                                : Element.Null,
                        HStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Primary,
                                    label: $"Add",
                                    disabled: State.entityId <= 0,
                                    action: Confirm),
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: "Cancel",
                                    action: Cancel)
                            })
                    });
            }

            private void Confirm()
            {
                RequestManager.Shared.ClaimAddMember(Props.claimEntityId, State.username);

                Props.savePermissionsAction?.Invoke(State.entityId, State.permissions);
            }
            private void Cancel() => Props.cancelAction?.Invoke();

            private void OnSearch(string value)
            {
                SetUsername(value);
                SetEntityId(0);
                SetPermissions(default);
                SetSearched(false);
                SetAlreadyMember(false);

                SearchCountdown.Stop();
                SearchCountdown = DoMotion.Countdown(0.5f, SearchPlayer);
            }

            private async void SearchPlayer()
            {
                if (!State.username.IsEmpty)
                {
                    var results = await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{State.username.ToLower()}'");
                    if (results.Length > 0)
                    {
                        var playerEntityId = results[0].EntityId;
                        SetEntityId(playerEntityId);

                        SetAlreadyMember(ClaimState.Get(Props.claimEntityId)?.Members.Any(s => s.PlayerEntityId == playerEntityId) ?? false);
                    }
                }

                SetSearched(true);
            }

            private void SetMemberPermission(ClaimMemberPermissionsCode perm, bool hasPerm) =>
                SetPermissions(State.permissions.SetPermission(perm, hasPerm));
        }

        [RishValueType]
        public struct AddMemberOverlayProps
        {
            public ulong claimEntityId;

            [IgnoreComparison]
            public Action<ulong, ClaimMemberPermissionsCode> savePermissionsAction;

            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct AddMemberOverlayState
        {
            public RishString username;
            public ulong entityId;
            public ClaimMemberPermissionsCode permissions;
            public bool searched;
            public bool alreadyMember;
        }
    }
}