using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal : RishElement<CharacterModalProps>
    {
        protected override Element Render() => UniqueModal.Create(
            type: ModalType.Character,
            size: Modal.Size.XXL,
            content: Content.Create(entityId: Props.entityId));
    }

    [RishValueType]
    public struct CharacterModalProps
    {
        public ulong entityId;
    }
}