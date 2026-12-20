using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class MemberViewContent : RishElement<MemberViewContentProps, MemberViewContentState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                AuthoritiesState.EmpirePlayerDataStateByRankChanged += AuthoritiesState_OnEmpirePlayerDataStateByRankChanged;
                AuthoritiesState.EmpireTerritoryDescChanged += SetupDropdownOptions;
            }
            void IMountingListener.ElementWillUnmount()
            {
                AuthoritiesState.EmpirePlayerDataStateByRankChanged -= AuthoritiesState_OnEmpirePlayerDataStateByRankChanged;
                AuthoritiesState.EmpireTerritoryDescChanged -= SetupDropdownOptions;
            }
            
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 4,
                children: new Children
                {
                    MemberHeader.Create(
                        empireEntityId: Props.empireEntityId,
                        playerEntityId: Props.playerEntityId,
                        rank: Props.rank,
                        rankTitle: Props.rankTitle,
                        playerName: Props.playerName,
                        playerTitle: Props.playerTitle,
                        isEditable: State.isEditing,
                        overlayChangedAction: Props.overlayChangedAction),
                    RTL.Create(
                        className: "tint-sand",
                        size: RTL.Size.S600,
                        details: RTLDetails.Complex(),
                        customColor: true),
                    State.isEditing
                        ? Dropdown.Create(
                            options: State.dropdownOptions,
                            index: State.dropdownIndex,
                            action: OnDropDownIndexChanged)
                        : H5.Create(
                            className: new ClassName
                            {
                                "themed",
                                "text-sand",
                                "text-center"
                            },
                            text: "Permissions"),
                    PermissionList.Create(permissions: Props.ranks[State.dropdownIndex].permissions),
                    State.isEditing
                        ? HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    type: SmallButton.Type.Secondary,
                                    label: "Save",
                                    disabled: Props.ranks[State.dropdownIndex].rank == Props.rank,
                                    action: OnSaveButtonClicked),
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    label: "Cancel",
                                    action: OnCancelButtonClicked)
                            })
                        : Global.EmpireRankState.IsEmperorRank(Props.rank) && Props.localPlayerRank.HasValue && Global.EmpireRankState.IsEmperorRank(Props.localPlayerRank.Value)
                            ? SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Transfer",
                                action: OnTransferButtonClicked)
                            : Props.localPlayerHasPromotePermissions && Props.localPlayerRank < Props.rank
                                ? SmallButton.Create(
                                    type: SmallButton.Type.Secondary,
                                    label: "Edit",
                                    action: OnEditRankButtonClicked)
                                : Element.Null
                });

            private void InitState()
            {
                SetupDropdownOptions();
                SetIsEditing(false);
            }

            private void SetupDropdownOptions()
            {
                using (ManagedContext.New())
                {
                    var dropdownOptions = new RishList<DropdownOption>();

                    foreach (var rankInfo in Props.ranks)
                    {
                        if (rankInfo.rank == Props.rank)
                        {
                            SetDropdownIndex(dropdownOptions.Count);
                        }

                        dropdownOptions.Add(new DropdownOption
                        {
                            label = $"Rank {{0}}: {{1}}|~{rankInfo.rank + 1}|~{rankInfo.title}",
                            disabled = rankInfo.rank <= Props.localPlayerRank ||
                                       AuthoritiesState.GetAvailableRankCount(rankInfo.rank) == 0
                        });
                    }

                    SetDropdownOptions(dropdownOptions);
                }
            }

            private void AuthoritiesState_OnEmpirePlayerDataStateByRankChanged(byte rank)
            {
                if (rank == Props.rank)
                {
                    SetupDropdownOptions();
                }
            }

            private void OnDropDownIndexChanged(int index) => SetDropdownIndex(index);

            private void OnEditRankButtonClicked() => SetIsEditing(!State.isEditing);

            private void OnTransferButtonClicked()
            {
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = TransferOwnershipOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                    });
                }
            }

            private void OnSaveButtonClicked()
            {
                Props.saveAction?.Invoke(Props.ranks[State.dropdownIndex].rank);

                OnCancelButtonClicked(); // Revert the changes and wait for a game-state update from the parent
            }

            private void OnCancelButtonClicked()
            {
                for (var i = 0; i < Props.ranks.Count; i++)
                {
                    if (Props.ranks[i].rank == Props.rank)
                    {
                        SetDropdownIndex(i);
                        break;
                    }
                }

                SetIsEditing(false);
            }
        }

        [RishValueType]
        public struct MemberViewContentProps
        {
            public byte? localPlayerRank;
            public bool localPlayerHasPromotePermissions;
            public ulong empireEntityId;
            public byte rank;
            public RishString rankTitle;
            public ulong playerEntityId;
            public RishString playerName;
            public RishString playerTitle;
            public RishList<RankInfo> ranks;

            [IgnoreComparison]
            public Action<byte> saveAction;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct MemberViewContentState
        {
            public RishList<DropdownOption> dropdownOptions;
            public int dropdownIndex;
            public bool isEditing;
        }
    }
}