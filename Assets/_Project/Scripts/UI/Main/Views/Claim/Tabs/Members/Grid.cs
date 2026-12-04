using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ClaimMembersTab
    {
        public partial class Grid : RishElement<GridProps, GridState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate += ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnUpdate -= ClaimMemberState_OnUpdate;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupMembersState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var children = new Children();
                for (int i = 0, n = State.membersIds.Count; i < n; i++)
                {
                    var entityId = State.membersIds[i];
                    var permissions = State.membersPermissions[i];

                    children.Add(Member.Create(
                        entityId: entityId,
                        permissions: permissions,
                        localPlayerPermissions: Props.localPlayerPermissions,
                        editMemberAction: OnEditMember));
                }

                return VScrollView.Create(
                    className: new ClassName
                    {
                        "claim-scroll-container",
                        "flex-grow-1"
                    },
                    children: FixedGrid.Create(
                        className: "flex-grow-1",
                        gapHorizontal: 6,
                        gapVertical: 2,
                        maxColumns: 2,
                        classNameHorizontal: "flex-grow-1",
                        children: children));
            }

            private void OnEditMember(ulong entityId)
            {
                var permissions = ClaimMemberPermissionsCode.None;
                for (int i = 0, n = State.membersIds.Count; i < n; i++)
                {
                    if (State.membersIds[i] != entityId) continue;

                    permissions = State.membersPermissions[i];
                    break;
                }

                if (permissions < ClaimMemberPermissionsCode.Member)
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    OnOverlay(EditMemberOverlay.Create(
                        claimEntityId: Props.claimEntityId,
                        entityId: entityId,
                        permissions: permissions,
                        confirmAction: SavePermissions,
                        onOverlay: OnOverlay));
                }
            }

            private void SavePermissions(ulong entityId, ClaimMemberPermissionsCode permissions) =>
                Props.savePermissionsAction?.Invoke(entityId, permissions);

            private void OnOverlay(Element content) => Props.onOverlay?.Invoke(content);

            private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
            {
                if (row.ClaimEntityId == Props.claimEntityId)
                {
                    SetupMembersState();
                }
            }

            private void ClaimMemberState_OnUpdate(EventContext context, ClaimMemberState oldRow, ClaimMemberState newRow)
            {
                if (newRow.ClaimEntityId == Props.claimEntityId)
                {
                    SetupMembersState();
                }
            }

            private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
            {
                if (row.ClaimEntityId == Props.claimEntityId)
                {
                    SetupMembersState();
                }
            }

            private void SetupMembersState()
            {
                using (ManagedContext.New())
                {
                    var ids = new RishList<ulong>();
                    var permissions = new RishList<ClaimMemberPermissionsCode>();

                    var state = ClaimState.Get(Props.claimEntityId);
                    if (state != null)
                    {
                        var sortedMembers = state.Members.OrderBy(a => a,
                            new ClaimModalCommon.MemberPermissionsComparer(state.OwnerPlayerEntityId));

                        foreach (var member in sortedMembers)
                        {
                            ids.Add(member.PlayerEntityId);
                            permissions.Add(member.GetClaimMemberPermissions(state));
                        }
                    }

                    SetMembersIds(ids);
                    SetMembersPermissions(permissions);
                }
            }
        }

        [RishValueType]
        public struct GridProps
        {
            public ulong claimEntityId;

            public ClaimMemberPermissionsCode localPlayerPermissions;

            [IgnoreComparison]
            public Action<ulong, ClaimMemberPermissionsCode> savePermissionsAction;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct GridState
        {
            public RishList<ulong> membersIds;
            public RishList<ClaimMemberPermissionsCode> membersPermissions;
        }
    }
}