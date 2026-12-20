using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class RankViewContent : RishElement<RankViewContentProps, RankViewContentState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetTitle(Props.title);
                SetPermissions(Props.permissions);
                SetNobilityThreshold(Props.nobilityThreshold);
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => VStack.Create(
                key: State.isEditing ? (ulong)1 : 0,
                className: "flex-grow-1",
                gap: 4,
                children: new Children
                {
                    RankHeader.Create(
                        rank: Props.rank,
                        title: State.title,
                        isEditable: State.isEditing,
                        changeAction: OnTitleEdited),
                    RTL.Create(
                        className: "tint-sand",
                        size: RTL.Size.S600,
                        details: RTLDetails.Complex(),
                        customColor: true),
                    H5.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-sand",
                            "text-center"
                        },
                        text: Global.EmpireRankState.IsNobleRank(Props.rank) ? "Nobility Requirement" : Global.EmpireRankState.IsCitizenRank(Props.rank) ? "Citizen requirement" : "Permissions"),
                    State.isEditing && Global.EmpireRankState.IsNobleRank(Props.rank)
                        ? NumericInput.Create(
                            value: State.nobilityThreshold,
                            step: 1,
                            onChange: OnNobilityThresholdChanged)
                        : Element.Null,
                    Global.EmpireRankState.IsNobleRank(Props.rank)
                        ? P.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "text-center"
                            },
                            text: $"Members will automatically obtain this rank when they donate <b>{{0}} {{1}}</b> to the empire.|~{State.nobilityThreshold}|~{ItemDesc.EmpireCurrencyName}",
                            enableRichText: true)
                        : Element.Null,
                    Global.EmpireRankState.IsCitizenRank(Props.rank)
                        ? P.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "text-center"
                            },
                            text: "All members of the empire will automatically obtain this rank.")
                        : Element.Null,
                    !Global.EmpireRankState.IsNobleRank(Props.rank) && !Global.EmpireRankState.IsCitizenRank(Props.rank)
                        ? PermissionList.Create(
                            permissions: State.permissions,
                            isEditable: State.isEditing && !Global.EmpireRankState.IsEmperorRank(Props.rank),
                            changeAction: OnPermissionChanged)
                        : Element.Null,
                    State.isEditing
                        ? HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    type: SmallButton.Type.Secondary,
                                    label: "Save",
                                    disabled: Props.title == State.title && RishUtils.SmartCompare(Props.permissions, State.permissions) && Props.nobilityThreshold == State.nobilityThreshold,
                                    action: OnSaveButtonClicked),
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    label: "Cancel",
                                    action: OnCancelButtonClicked)
                            })
                        : Props.localPlayerRank.HasValue && Global.EmpireRankState.IsEmperorRank(Props.localPlayerRank.Value) && !Global.EmpireRankState.IsCitizenRank(Props.rank)
                            ? SmallButton.Create(
                                type: SmallButton.Type.Secondary,
                                label: "Edit Rank",
                                action: OnEditRankButtonClicked)
                            : Element.Null
                });

            private void OnTitleEdited(string value) => SetTitle(value);

            private void OnPermissionChanged(int index, bool value)
            {
                using (ManagedContext.New())
                {
                    var permissions = new RishList<bool> { State.permissions };
                    permissions[index] = value;

                    SetPermissions(permissions);
                }
            }

            private void OnNobilityThresholdChanged(int value) => SetNobilityThreshold(value);

            private void OnEditRankButtonClicked() => SetIsEditing(!State.isEditing);

            private void OnSaveButtonClicked()
            {
                Props.saveAction?.Invoke(State.title, State.permissions, State.nobilityThreshold);

                OnCancelButtonClicked(); // Revert the changes and wait for a game-state update from the parent
            }

            private void OnCancelButtonClicked()
            {
                SetTitle(Props.title);
                SetPermissions(Props.permissions);
                SetNobilityThreshold(Props.nobilityThreshold);
                SetIsEditing(false);
            }
        }

        [RishValueType]
        public struct RankViewContentProps
        {
            public byte? localPlayerRank;
            public byte rank;
            public RishString title;
            public RishList<bool> permissions;
            public int nobilityThreshold;

            [IgnoreComparison]
            public Action<RishString, RishList<bool>, int> saveAction;
        }

        [RishValueType]
        public struct RankViewContentState
        {
            public RishString title;
            public RishList<bool> permissions;
            public int nobilityThreshold;
            public bool isEditing;
        }
    }
}