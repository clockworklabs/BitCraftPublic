using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class MemberList : RishElement<MemberListProps, MemberListState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                AuthoritiesState.EmpirePlayerDataStateByRankChanged += AuthoritiesState_OnEmpirePlayerDataStateByRankChanged;
            }
            void IMountingListener.ElementWillUnmount()
            {
                AuthoritiesState.EmpirePlayerDataStateByRankChanged -= AuthoritiesState_OnEmpirePlayerDataStateByRankChanged;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupMembers();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var members = new Children();

                foreach (var member in State.members)
                {
                    members.Add(Div.Create(
                        style: new Style { height = 80 },
                        children: AbstractDropdown.Option.Create(
                            key: member.entityId,
                            selected: member.entityId == Props.selectedPlayerEntityId,
                            option: new DropdownOption
                            {
                                index = members.Count,
                                label = member.username,
                                skipI18n = true,
                            },
                            action: OnDropDownItemClicked)));
                }

                return VStack.Create(children: members);
            }

            private void SetupMembers()
            {
                using (ManagedContext.New())
                {
                    var members = new RishList<MemberInfo>();

                    foreach (var empirePlayerDataState in AuthoritiesState.GetEmpirePlayerDataStates(Props.rank))
                    {
                        members.Add(new MemberInfo
                        {
                            entityId = empirePlayerDataState.EntityId,
                            username = AuthoritiesState.GetUsername(empirePlayerDataState.EntityId)
                        });
                    }

                    SetMembers(members);
                }
            }

            private void AuthoritiesState_OnEmpirePlayerDataStateByRankChanged(byte rank)
            {
                if (rank == Props.rank)
                {
                    SetupMembers();
                }
            }

            private void OnDropDownItemClicked(int index) => Props.memberSelectedAction?.Invoke(State.members[index].entityId);
        }

        [RishValueType]
        public struct MemberListProps
        {
            public byte rank;
            public ulong selectedPlayerEntityId;

            [IgnoreComparison]
            public Action<ulong> memberSelectedAction;
        }

        [RishValueType]
        public struct MemberListState
        {
            public ulong selectedPlayerEntityId;
            public RishList<MemberInfo> members;
        }

        [RishValueType]
        public struct MemberInfo
        {
            public ulong entityId;
            public RishString username;
        }
    }
}