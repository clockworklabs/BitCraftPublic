using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class EditMemberOverlay : RishElement<EditMemberOverlayProps, EditMemberOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetPermissions(Props.permissions);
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
                    H4.Create(text: "Edit Claim Member"),
                    MemberContainer.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: Props.entityId,
                        content: VStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                PermissionsToggles.Create(
                                    permissions: State.permissions,
                                    togglePermissionAction: SetMemberPermission),

                                VStack.Create(
                                    gap: 2,
                                    children: new Children
                                    {
                                        SmallButton.Create(className: "w-100", label: "Transfer Ownership", type: SmallButton.Type.Secondary, action: StartOwnershipTransfer),
                                        Props.permissions.HasFlag(ClaimMemberPermissionsCode.CoOwner)
                                            ? SmallButton.Create(className: "w-100", label: "Remove Co-Owner", type: SmallButton.Type.Secondary, action: StartRemoveCoOwner)
                                            : SmallButton.Create(className: "w-100", label: "Make Co-Owner", type: SmallButton.Type.Secondary, action: StartCoOwner),
                                        SmallButton.Create(className: "w-100", label: "Remove Member", type: SmallButton.Type.Secondary, action: StartRemoveMember)
                                    })
                            }),
                        contentGap: 3),
                    HStack.Create(
                        gap: 2,
                        className: "w-100",
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Primary,
                                label: "Save",
                                disabled: Props.permissions == State.permissions,
                                action: Confirm),
                            SmallButton.Create(
                                className: "flex-fill",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: Cancel)
                        })
                });

            private void StartOwnershipTransfer()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(OwnershipTransferOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: Props.entityId,
                        cancelAction: Cancel));
                }
            }
            private void StartCoOwner()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(CoOwnershipOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: Props.entityId,
                        confirmAction: ConfirmCoOwner,
                        cancelAction: Cancel));
                }
            }
            private void ConfirmCoOwner()
            {
                SetMemberPermission(ClaimMemberPermissionsCode.CoOwner, true);
                Confirm();
            }
            private void StartRemoveCoOwner()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(CoOwnershipOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: Props.entityId,
                        isRemove: true,
                        confirmAction: ConfirmRemoveCoOwner,
                        cancelAction: Cancel));
                }
            }
            private void ConfirmRemoveCoOwner()
            {
                SetMemberPermission(ClaimMemberPermissionsCode.CoOwner, false);
                Confirm();
            }

            private void StartRemoveMember()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(RemoveMemberOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: Props.entityId,
                        cancelAction: Cancel));
                }
            }

            private void SetMemberPermission(ClaimMemberPermissionsCode perm, bool hasPerm)
            {
                SetPermissions(State.permissions.SetPermission(perm, hasPerm));
            }

            private void Confirm() => Props.confirmAction?.Invoke(Props.entityId, State.permissions);

            private void Cancel() => OnOverlay(Element.Null);

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);
        }

        [RishValueType]
        public struct EditMemberOverlayProps
        {
            public ulong claimEntityId;
            public ulong entityId;
            public ClaimMemberPermissionsCode permissions;

            [IgnoreComparison]
            public Action<ulong, ClaimMemberPermissionsCode> confirmAction;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct EditMemberOverlayState
        {
            public ClaimMemberPermissionsCode permissions;
        }
    }
}