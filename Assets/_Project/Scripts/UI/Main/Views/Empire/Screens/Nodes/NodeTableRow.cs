using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class NodeTableRow : RishElement<NodeTableRowProps, NodeTableRowState>, IMountingListener, IPropsListener
        {
            private uint _timerId;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate += EmpireNodeState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= EmpireNodeState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();

                if (Props.empireNodeEntityId != 0)
                {
                    Timer.ClearInterval(_timerId);
                    _timerId = Timer.SetInterval(Interval.HundredMs, OnTimerTick);
                }
            }
            void IPropsListener.PropsWillChange()
            {
                Timer.ClearInterval(_timerId);
            }

            protected override Element Render() => TableRow.Create(
                children: new Children
                {
                    SimpleTooltip.Create(
                        content: BadgeLabel.Create(
                            badge: State.watchtower ? BasicIcons.Watchtower : BasicIcons.Claim,
                            label: State.nodeName,
                            skipI18N: true,
                            ellipsis: true),
                        text: State.nodeName,
                        skipI18N: true),
                    SimpleTooltip.Create(
                        content: P.Create(
                            className: new ClassName
                            {
                                "text-nowrap",
                                "text-ellipsis"
                            },
                            text: State.empireName,
                            skipI18N: true),
                        text: State.empireName,
                        skipI18N: true),
                    P.Create(text: State.offsetCoordinates.HasValue ? $"N {{0}}, E {{1}}|~{State.offsetCoordinates.Value.Z}|~{State.offsetCoordinates.Value.X}" : null),
                    P.Create(text: "Uncontested"),
                    State.watchtower
                        ? SimpleTooltip.Create(
                            content: ProgressBar.Create(
                                value: (float)State.energy / ParametersDesc.Values.EmpireNodeMaxEnergy,
                                color: ProgressBar.Color.Blue),
                            text: $"{{0}} / {{1}}|~{State.energy}|~{ParametersDesc.Values.EmpireNodeMaxEnergy}"
                        )
                        : Div.Create(),
                    State.watchtower
                        ? UpkeepTooltip.Create(
                            watchtowerEntityId: Props.empireNodeEntityId,
                            content: P.Create(text: $"{{0}} per day|~{State.upkeep * 24}"))
                        : P.Create(text: "—"),
                    State.watchtower
                        ? SimpleTooltip.Create(
                            content: BadgeLabel.Create(
                                badge: BasicIcons.Timer,
                                label: State.energy == 0 ? "Out of energy" : TimeFormat.Medium(State.energyDuration / 1000f)),
                            text: State.energy == 0 ? "Out of energy" : TimeFormat.Long(State.energyDuration / 1000f))
                        : Div.Create(),
                    State.location.HasValue
                        ? HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(action: Sappy.CopyCoordinatesHyperlink, icon: BasicIcons.Link, type: SmallButton.Type.Secondary),
                                SmallButton.Create(action: Sappy.ShowOnMap, icon: BasicIcons.Pin, type: SmallButton.Type.Secondary),
                                State.watchtower
                                    ? SmallDropdown.Create(
                                        action: Sappy.OnDropdown,
                                        placeholderIcon: BasicIcons.Ellipsis,
                                        buttonType: SmallButton.Type.Secondary,
                                        index: -1,
                                        menuClassName: "empire-nodes-dropdown",
                                        options: new RishList<DropdownOption>
                                        {
                                            "Transfer Ownership"
                                        })
                                    : Element.Null,
                            })
                        : Div.Create()
                });

            private void InitState()
            {
                if (!Global.EmpireState.TryGet(Props.empireEntityId, out var empireState))
                {
                    return;
                }

                SetNodeName(NodesState.GetName(Props.empireNodeEntityId));
                SetEmpireName(empireState.CensoredName);
                SetWatchtower(false);
                SetUpkeep(0);

                Global.OffsetCoordinatesSmallMessage location;
                if (Global.EmpireNodeState.TryGet(Props.empireNodeEntityId, out var empireNodeState))
                {
                    location = empireNodeState.Location;
                    SetEnergy(empireNodeState.Energy);
                    SetUpkeep(empireNodeState.Upkeep);
                    SetEnergyDuration(empireNodeState.EnergyDuration);
                    SetWatchtower(true);
                }
                else if (Global.EmpireSettlementState.TryGet(Props.empireNodeEntityId, out var empireSettlementState))
                {
                    location = empireSettlementState.Location;
                }
                else
                {
                    location = null;
                }

                if (location == null)
                {

                    SetLocation(null);
                    SetOffsetCoordinates(null);
                }
                else
                {
                    SetLocation(location.Coordinates);
                    SetOffsetCoordinates(location.ToOffsetCoordinates() / 3);
                }
            }

            private void OnTimerTick() => SetEnergyDuration(State.energyDuration - 100);

            private void EmpireNodeState_OnUpdate(Global.EventContext dbEvent, Global.EmpireNodeState oldValue, Global.EmpireNodeState newValue)
            {
                if (newValue.EntityId != Props.empireNodeEntityId)
                {
                    return;
                }

                SetEnergy(newValue.Energy);
                SetUpkeep(newValue.Upkeep);
                SetEnergyDuration(newValue.EnergyDuration);
            }

            [SapTarget]
            private void CopyCoordinatesHyperlink()
            {
                if (!State.offsetCoordinates.HasValue) return;
                Hyperlinks.CopyCoordHyperlink(State.offsetCoordinates.Value.X, State.offsetCoordinates.Value.Z);
            }

            [SapTarget]
            private void ShowOnMap()
            {
                if (!State.location.HasValue) return;
                CameraController.Instance.GoToMap(State.location.Value);
            }

            [SapTarget]
            private void OnDropdown(int index)
            {
                if (!State.location.HasValue || !State.watchtower) return;

                using (ManagedContext.New())
                {
                    OnOverlay(TransferWatchtowerOwnership.Create(watchtowerEntityId: Props.empireNodeEntityId, close: Sappy.CloseOverlay));
                }
            }

            [SapTarget]
            private void CloseOverlay() => OnOverlay(default);
        }

        [RishValueType]
        public struct NodeTableRowProps
        {
            public ulong empireEntityId;
            public ulong empireNodeEntityId;

            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct NodeTableRowState
        {
            public RishString nodeName;
            public RishString empireName;
            public SmallHexTile? location;
            public OffsetCoordinates? offsetCoordinates;
            public int energy;
            public int upkeep;
            public long energyDuration;
            public bool watchtower;
        }
    }
}