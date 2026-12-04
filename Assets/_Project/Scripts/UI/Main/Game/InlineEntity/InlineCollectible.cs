using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InlineCollectible : RishElement<InlineCollectibleProps>
    {
        protected override Element Render() => CollectibleDesc.TryGet(Props.id, out var desc)
            ? InlineEntity.Create(
                name: desc.Name,
                spriteSize: InlineEntity.SpriteSize.Small,
                spriteAddress: desc.IconAssetName,
                hyperlink: Hyperlinks.CreateCollectibleHyperlink(Props.id))
            : Element.Null;
    }

    [RishValueType]
    public struct InlineCollectibleProps
    {
        public int id;
    }
}