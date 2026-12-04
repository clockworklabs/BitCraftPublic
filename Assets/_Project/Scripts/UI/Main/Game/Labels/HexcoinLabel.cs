using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HexcoinLabel : RishElement<HexcoinLabelProps>
    {
        public enum LabelHierarchy { P, H6, H5 }

        private const int HexcoinId = 1;

        private static string _spriteAddress;
        private static string SpriteAddress => _spriteAddress ??= ItemDesc.Get(HexcoinId).GetSpriteAddress();

        protected override Element Render() => SpriteLabel.Create(
            spriteAddress: SpriteAddress,
            label: $"{Props.value}",
            labelHierarchy: (SpriteLabel.LabelHierarchy)Props.labelHierarchy);
    }

    [RishValueType]
    public struct HexcoinLabelProps
    {
        public int value;
        public HexcoinLabel.LabelHierarchy labelHierarchy;
    }
}