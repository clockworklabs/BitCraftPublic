using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireCurrencyRequirement : RishElement<DustRequirementProps>
    {
        protected override Element Render() => TileStat.Create(
            iconSpriteAddress: ItemDesc.EmpireCurrencySpriteAddress,
            name: ItemDesc.EmpireCurrencyName,
            count: Props.count,
            required: Props.required);
    }

    [RishValueType]
    public struct DustRequirementProps
    {
        public int count;
        public int required;
    }
}