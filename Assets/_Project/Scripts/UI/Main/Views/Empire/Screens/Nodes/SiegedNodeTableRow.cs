using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class SiegedNodeTableRow : RishElement<SiegedNodeTableRowProps, SiegedNodeTableRowState>, IMountingListener, IPropsListener
        {
            private uint _timerId;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate += EmpireNodeState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate += EmpireNodeSiegeState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireNodeState.OnUpdate -= EmpireNodeState_OnUpdate;
                SpacetimeService.global.Db.EmpireNodeSiegeState.OnUpdate -= EmpireNodeSiegeState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                InitState();

                Timer.ClearInterval(_timerId);
                _timerId = Timer.SetInterval(Interval.HundredMs, OnTimerTick);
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
                            badge: BasicIcons.Watchtower,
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
                    P.Create(text: $"N {{0}}, E {{1}}|~{State.offsetCoordinates.Z}|~{State.offsetCoordinates.X}"),
                    Div.Create(
                        className: "text-red",
                        children: BadgeLabel.Create(
                            badge: State.isDefending ? BasicIcons.Armor : BasicIcons.Weapon,
                            label: State.startTimestamp == 0 ? "Marked for attack" : State.isDefending ? $"Defending for {{0}}|~{TimeFormat.Short(State.statusDuration / 1000f)}" : $"Attacking for {{0}}|~{TimeFormat.Short(State.statusDuration / 1000f)}")),
                    SimpleTooltip.Create(
                        content: ProgressBar.Create(
                            value: (float)State.TotalEnergy / ParametersDesc.Values.EmpireNodeMaxEnergy,
                            color: ProgressBar.Color.Blue),
                        text: $"{{0}} / {{1}}|~{State.TotalEnergy}|~{ParametersDesc.Values.EmpireNodeMaxEnergy}"),
                    UpkeepTooltip.Create(
                        watchtowerEntityId: Props.empireNodeEntityId,
                        content: P.Create(text: State.upkeepPaused ? "Paused" : $"{{0}} per day|~{State.upkeep * 24}")),
                    SimpleTooltip.Create(
                        content: BadgeLabel.Create(
                            badge: BasicIcons.Timer,
                            label: State.startTimestamp == 0 ? "Not started" : State.TotalEnergy > 0 ? TimeFormat.Medium(State.energyDuration / 1000f) : "Out of energy"),
                        text: State.startTimestamp == 0 ? "Not started" : State.TotalEnergy > 0 ? TimeFormat.Long(State.energyDuration / 1000f) : "Out of energy"),
                    HStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            SmallButton.Create(action: Sappy.CopyCoordinatesHyperlink, icon: BasicIcons.Link, type: SmallButton.Type.Secondary),
                            SmallButton.Create(action: Sappy.ShowOnMap, icon: BasicIcons.Pin, type: SmallButton.Type.Secondary)
                        }),
                });

            private async void InitState()
            {
                if (!Global.EmpireNodeState.TryGet(Props.empireNodeEntityId, out var empireNodeState) ||
                    !Global.EmpireNodeSiegeState.TryGet(Props.empireNodeSiegeStateEntityId, out var empireNodeSiegeState) ||
                    !Global.EmpireState.TryGet(empireNodeState.EmpireEntityId, out var empireState))
                {
                    return;
                }

                var startTimeStamp = empireNodeSiegeState.StartTimestamp?.MicrosecondsSinceUnixEpoch ?? 0;
                var isDefending = empireNodeState.EmpireEntityId == Props.empireEntityId;
                SetUpkeep(empireNodeState.Upkeep);
                SetUpkeepPaused(empireNodeSiegeState.Active);

                SetNodeName(await GetNodeName(isDefending));
                SetEmpireName(empireState.CensoredName);
                SetLocation(empireNodeState.Location.Coordinates);
                SetOffsetCoordinates(empireNodeState.Location.ToOffsetCoordinates() / 3);
                SetStartTimestamp(empireNodeSiegeState.StartTimestamp != null ? (ulong)empireNodeSiegeState.StartTimestamp.Value.MicrosecondsSinceUnixEpoch : 0);
                SetIsDefending(isDefending);
                SetStatusDuration((ulong)ServerTime.CurrentTime - (ulong)startTimeStamp / 1000);
                SetHealth(State.isDefending ? empireNodeState.Energy : 0);
                SetEnergy(empireNodeSiegeState.Energy);
                SetEnergyDuration(Global.EmpireNodeSiegeState.GetEnergyDuration(State.TotalEnergy, State.startTimestamp));
            }

            private async Task<string> GetNodeName(bool isDefending)
            {
                if (isDefending)
                {
                    return NodesState.GetName(Props.empireNodeEntityId);
                }

                var nicknameStates = await SpacetimeService.conn.Db.BuildingNicknameState.RemoteQuery($"WHERE entity_id = {Props.empireNodeEntityId}");

                return nicknameStates.FirstOrDefault()?.CensoredNickname;
            }

            private void OnTimerTick()
            {
                SetStatusDuration(State.statusDuration + 100);
                SetEnergyDuration(State.energyDuration - 100);
            }

            private void EmpireNodeState_OnUpdate(Global.EventContext dbEvent, Global.EmpireNodeState oldValue, Global.EmpireNodeState newValue)
            {
                if (newValue.EntityId != Props.empireNodeEntityId)
                {
                    return;
                }

                SetUpkeep(newValue.Upkeep);
                if (!State.isDefending) return;
                SetHealth(newValue.Energy);
                SetEnergyDuration(Global.EmpireNodeSiegeState.GetEnergyDuration(State.TotalEnergy, State.startTimestamp));
            }

            private void EmpireNodeSiegeState_OnUpdate(Global.EventContext dbEvent, Global.EmpireNodeSiegeState oldValue, Global.EmpireNodeSiegeState newValue)
            {
                if (newValue.EntityId != Props.empireNodeSiegeStateEntityId)
                {
                    return;
                }

                SetStartTimestamp(newValue.StartTimestamp != null ? (ulong)newValue.StartTimestamp.Value.MicrosecondsSinceUnixEpoch : 0);
                SetEnergy(newValue.Energy);
                SetUpkeepPaused(newValue.Active);
                SetEnergyDuration(Global.EmpireNodeSiegeState.GetEnergyDuration(State.TotalEnergy, State.startTimestamp));
            }

            [SapTarget]
            private void ShowOnMap() => CameraController.Instance.GoToMap(State.location);

            [SapTarget]
            private void CopyCoordinatesHyperlink() => Hyperlinks.CopyCoordHyperlink(State.offsetCoordinates.X, State.offsetCoordinates.Z);
        }

        [RishValueType]
        public struct SiegedNodeTableRowProps
        {
            public ulong empireEntityId;
            public ulong empireNodeEntityId;
            public ulong empireNodeSiegeStateEntityId;
        }

        [RishValueType]
        public struct SiegedNodeTableRowState
        {
            public RishString nodeName;
            public RishString empireName;
            public SmallHexTile location;
            public OffsetCoordinates offsetCoordinates;
            public ulong startTimestamp;
            public bool isDefending;
            public ulong statusDuration;
            public int health;
            public int energy;
            public int upkeep;
            public bool upkeepPaused;
            public long energyDuration;

            public int TotalEnergy => health + energy;
        }
    }
}