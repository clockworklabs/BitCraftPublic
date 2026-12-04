using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InlineAbilityCustom : RishElement<InlineAbilityCustomProps>
    {
        protected override Element Render() => AbilityCustomDesc.TryGet(Props.id, out var desc)
            ? InlineEntity.Create(
                name: desc.AbilityName,
                spriteSize: InlineEntity.SpriteSize.Small,
                spriteAddress: desc.IconPath,
                hyperlink: Hyperlinks.CreateAbilityCustomHyperlink(Props.id))
            : Element.Null;
    }

    [RishValueType]
    public struct InlineAbilityCustomProps
    {
        public int id;
    }
}