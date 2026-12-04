using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InlineCargo : RishElement<InlineCargoProps>
    {
        protected override Element Render() => CargoDesc.TryGet(Props.id, out var desc)
            ? InlineEntity.Create(
                name: desc.Name,
                spriteSize: InlineEntity.SpriteSize.Small,
                spriteAddress: desc.IconAssetName,
                hyperlink: Hyperlinks.CreateCargoHyperlink(Props.id))
            : Element.Null;
    }

    [RishValueType]
    public struct InlineCargoProps
    {
        public int id;
    }
}