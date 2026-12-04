using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InlineEnemy : RishElement<InlineEnemyProps>
    {
        protected override Element Render() => EnemyDesc.TryGet(Props.type, out var desc)
            ? InlineEntity.Create(
                name: desc.Name,
                spriteSize: InlineEntity.SpriteSize.Small,
                spriteAddress: desc.IconAddress,
                hyperlink: Hyperlinks.CreateEnemyHyperlink(Props.type))
            : Element.Null;
    }

    [RishValueType]
    public struct InlineEnemyProps
    {
        public EnemyType type;
    }
}