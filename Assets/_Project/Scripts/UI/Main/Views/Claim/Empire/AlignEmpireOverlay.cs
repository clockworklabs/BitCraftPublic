using System;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Global;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView
    {
        private partial class AlignEmpireOverlay : RishElement<AlignEmpireOverlayProps, AlignEmpireOverlayState>, IMountingListener
        {
            private Task<EmpireState[]> SearchTask { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                SearchTask = null;
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-overlay",
                    "text-center"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Align Empire"),
                    P.Create(text: "Once you're part of the empire, you can withdraw from it at any time."),
                    P.Create(text: "Search for an empire by name to align to."),
                    SearchBar.Create(value: State.searchText, placeholder: "Empire name", onChange: Sappy.OnTextInputChanged),
                    State.empireEntityId > 0
                        ? Square.Create(
                            className: new ClassName
                            {
                                "themed",
                                "tint-wine--10",
                                "p-3"
                            },
                            radius: 2,
                            children: HStack.Create(
                                className: new ClassName
                                {
                                    "justify-content-center",
                                    "align-items-center"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    Icon.Create(size: 3, symbol: SimplifiedIcons.Empire),
                                    H5.Create(text: State.empireName, skipI18N: true)
                                }))
                        : !State.searchText.IsEmpty
                            ? P.Create(
                                className: "text-red",
                                text: $"No empire named \"{{0}}\" found.|~{State.searchText}")
                            : Element.Null,
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Join",
                                disabled: State.empireEntityId == 0,
                                action: Sappy.OnJoinButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: SappyProps.CloseAction)
                        })
                });

            [SapTarget]
            private void OnTextInputChanged(string value)
            {
                SetEmpireEntityId(0);
                SetSearchText(value);

                var empire = EmpireState.GetByName(value);
                SetEmpireEntityId(empire?.EntityId ?? 0);
                SetEmpireName(empire?.CensoredName);
            }

            [SapTarget]
            private void OnJoinButtonClicked()
            {
                RequestManager.Shared.EmpireClaimJoin(Props.buildingEntityId, State.empireEntityId);

                CloseAction();
            }
        }

        [RishValueType]
        public struct AlignEmpireOverlayProps
        {
            public ulong buildingEntityId;

            [IgnoreComparison]
            public Action closeAction;
        }

        [RishValueType]
        public struct AlignEmpireOverlayState
        {
            public RishString searchText;
            public ulong empireEntityId;
            public RishString empireName;
        }
    }
}