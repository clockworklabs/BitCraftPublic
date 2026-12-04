using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InlineResource : RishElement<InlineResourceProps>
    {
        protected override Element Render() => ResourceDesc.TryGet(Props.id, out var desc)
            ? InlineEntity.Create(
                name: desc.Name,
                spriteSize: InlineEntity.SpriteSize.Small,
                spriteAddress: desc.IconAssetName,
                hyperlink: Hyperlinks.CreateResourceHyperlink(Props.id))
            : Element.Null;
    }

    [RishValueType]
    public struct InlineResourceProps
    {
        public int id;
    }
}