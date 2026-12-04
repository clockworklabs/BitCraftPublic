using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InlineKnowledgeScroll : RishElement<InlineKnowledgeScrollProps>
    {
        protected override Element Render() => KnowledgeScrollDesc.TryGet(Props.id, out var desc)
            ? InlineEntity.Create(
                name: desc.Title,
                spriteSize: InlineEntity.SpriteSize.Small,
                spriteAddress: desc.Item.IconAssetName,
                hyperlink: Hyperlinks.CreateKnowledgeHyperlink(Props.id))
            : Element.Null;
    }

    [RishValueType]
    public struct InlineKnowledgeScrollProps
    {
        public int id;
    }
}