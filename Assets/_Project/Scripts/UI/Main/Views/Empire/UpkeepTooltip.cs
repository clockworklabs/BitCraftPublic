using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class UpkeepTooltip : RishElement<UpkeepTooltipProps, UpkeepTooltipState>, IPropsListener<UpkeepTooltipProps>
    {
        void IPropsListener<UpkeepTooltipProps>.PropsDidChange(UpkeepTooltipProps? previous)
        {
            if (!previous.HasValue || previous.Value.watchtowerEntityId != Props.watchtowerEntityId)
            {
                Setup();
            }
        }

        void IPropsListener<UpkeepTooltipProps>.PropsWillChange() { }

        protected override Element Render() => !State.text.IsEmpty ? SimpleTooltip.Create(content: Props.content, text: State.text, showTip: true) : Props.content;

        private void Setup()
        {
            var node = Global.EmpireNodeState.Get(Props.watchtowerEntityId);
            var empire = node != null ? Global.EmpireState.Get(node.EmpireEntityId) : null;
            var parameters = ParametersDesc.Values;
            if (node == null || empire == null || empire.OwnerType == Global.EmpireOwnerType.Npc || parameters == null)
            {
                SetText(null);
                return;
            }

            var assignedChunks = SpacetimeService.global.Db.EmpireChunkState.WatchtowerEntityId.Filter(Props.watchtowerEntityId).Count();
            var empireChunks = (double)SpacetimeService.global.Db.EmpireChunkState.EmpireEntityId.Filter(node.EmpireEntityId).Count();
            var territoryUpkeep = assignedChunks * parameters.EmpireWatchtowerUpkeepPerChunk;
            var multiplier = 1 + parameters.EmpireWatchtowerUpkeepPerTotalChunks * empireChunks * empireChunks;
            SetText($"Watchtower territory cost: {{0}}\nEmpire territory multiplier: {{1}}\nTotal cost per hour: {{2}}|~{territoryUpkeep:0.########}|~{multiplier:0.########}|~{node.Upkeep}");
        }
    }

    [RishValueType]
    public struct UpkeepTooltipProps
    {
        public ulong watchtowerEntityId;
        public Element content;
    }

    [RishValueType]
    public struct UpkeepTooltipState
    {
        public RishString text;
    }
}