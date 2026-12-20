using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    // TODO: Old copy and paste from Claim AddMemberOverlay. We need to clean RentalTerminal.
    public partial class AddMemberOverlay : RishElement<AddMemberOverlayProps>
    {
        protected override Element Render()
        {
            return Modal.Overlay.Create(
                className: Props.overlayClassName,
                border: RTLDetails.Balanced(),
                content: AddMemberView.Create(props: Props));
        }

        public partial class AddMemberView : RishElement<AddMemberOverlayProps, AddMemberOverlayState>
        {
            protected override Element Render()
            {
                var statusMessage = GetStatusMessageElement();

                return VStack.Create(
                    gap: 3,
                    className: new ClassName(Props.viewClassName)
                    {
                        "align-items-center",
                        "text-center"
                    },
                    children: new Children
                    {
                        Props.title.IsEmpty ? Element.Null : H4.Create(text: Props.title),
                        Props.instruction.IsEmpty ? Element.Null : P.Create(text: Props.instruction),
                        Props.subTitle.IsEmpty ? Element.Null : H6.Create(text: Props.subTitle),
                        Div.Create(
                            className: "w-100",
                            children: SubmitTextInput.Create(
                                context: UIContext.Modal,
                                type: ButtonType.SubmitChatMessage,
                                value: State.inputText,
                                autoFocus: true,
                                buttonLabel: "Search",
                                onChange: OnChangeText,
                                submitAction: SubmitSearch)),
                        statusMessage,
                        HStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Primary,
                                    label: $"Add",
                                    disabled: State.addMemberStatus == AddMemberStatusCode.UserDoesNotExist ||
                                              State.addMemberStatus == AddMemberStatusCode.NotSearched,
                                    action: () => Props.confirmAddMemberAction(State.memberData)),
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: "Cancel",
                                    action: Props.cancelAddMemberAction)
                            })
                    });
            }

            [RequiresManagedContext]
            private Element GetStatusMessageElement()
            {
                switch (State.addMemberStatus)
                {
                    case AddMemberStatusCode.UserDoesNotExist:
                        return P.Create(className: "text-red", text: $"No user named '{{0}}' found.|~{State.inputText}");
                    //note: this is not in comp, so it's been disabled. Might be useful.
                    case AddMemberStatusCode.UserAlreadyAdded:
                    // return P.Create(className: "text-red", text: $"{State.memberData.UserName} is already a trusted guest.");
                    case AddMemberStatusCode.UserExists:
                        {
                            return MemberContainer.Create(
                                memberData: State.memberData,
                                portraitType: ClaimModalCommon.GetRentMemberPortrait(Props.claimEntityId,
                                    State.memberData.EntityId),
                                content: Props.editPermissions ? CreateEditPermissionsContainer() : Element.Null,
                                contentGap: Props.editPermissions ? 3 : 0);
                        }
                    default: return Element.Null;
                }
            }

            [RequiresManagedContext]
            private Element CreateEditPermissionsContainer()
            {
                return MemberPermissionOptions.Create(
                    memberData: State.memberData,
                    togglePermissionAction: SetMemberPermission);
            }

            private void OnChangeText(string text)
            {
                SetInputText((RishString)text);
                SetAddMemberStatus(AddMemberStatusCode.NotSearched);
            }

            private async void SubmitSearch()
            {
                var results =
                    await SpacetimeService.global.Db.PlayerLowercaseUsernameState.RemoteQuery($"WHERE username_lowercase = '{State.inputText.ToLower()}'");
                var status = AddMemberStatusCode.UserDoesNotExist;
                var userName = "";
                ulong userEntityId = 0;
                var userTitle = "";
                if (results.Length > 0)
                {
                    // There can be only one result, names should be unique.
                    var entityId = results[0].EntityId;

                    var experienceResultTask =
                        SpacetimeService.conn.Db.ExperienceState.RemoteQuery($"WHERE entity_id = {entityId}");
                    var experienceResults = await experienceResultTask;
                    var experienceState = experienceResults[0];

                    var result2 = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {entityId}");
                    userName = result2[0].CensoredUsername;
                    var bestSkill = experienceState.GetBestSkill();
                    userTitle = ClaimModalCommon.GetMemberTitle(bestSkill);
                    userEntityId = entityId;

                    // Player is already a member of the claim
                    status = Props.members.Any(m => m == entityId)
                        ? AddMemberStatusCode.UserAlreadyAdded
                        : AddMemberStatusCode.UserExists;
                }

                //update state
                SetAddMemberStatus(status);

                //note: permissions are by default all false.
                SetMemberData(new MemberData(userEntityId, userName, userTitle));
            }

            public void SetMemberPermission(ClaimMemberPermissionsCode perm, bool hasPerm)
            {
                var memberData = State.memberData;
                memberData.Permissions = State.memberData.Permissions.SetPermission(perm, hasPerm);

                SetMemberData(memberData);
            }
        }
    }

    [RishValueType]
    public struct AddMemberOverlayProps
    {
        public ulong claimEntityId;

        public Action<MemberData> confirmAddMemberAction;
        public Action cancelAddMemberAction;
        public RishList<ulong> members;
        public RishString title;
        public RishString instruction;
        public RishString subTitle;
        public ClassName viewClassName;
        public bool editPermissions;
        public ClassName overlayClassName;
    }

    [RishValueType]
    public struct AddMemberOverlayState
    {
        public RishString inputText;
        public AddMemberStatusCode addMemberStatus;
        public MemberData memberData;
    }

    public enum AddMemberStatusCode
    {
        NotSearched = 0,
        UserDoesNotExist = 1,
        UserExists = 2,
        UserAlreadyAdded = 3,
    }
}