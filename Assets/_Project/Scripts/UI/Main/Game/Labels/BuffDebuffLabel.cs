using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class BuffDebuffLabel : RishElement<BuffDebuffLabelProps>
    {
        protected override Element Render()
        {
            if (!BuffDesc.TryGet(Props.id, out var buffDesc)) return Element.Null;

            return LargeLabel.Create(
                label: buffDesc.Description,
                badgeIcon: buffDesc.IconAssetName,
                badgeColor: buffDesc.Beneficial ? BuffDebuffBadge.Color.Green : BuffDebuffBadge.Color.Red);
        }
    }

    [RishValueType]
    public struct BuffDebuffLabelProps
    {
        public int id;
    }
}