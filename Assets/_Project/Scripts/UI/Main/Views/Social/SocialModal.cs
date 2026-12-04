using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal : RishElement<NoProps, SocialModalState>
    {
        protected override Element Render() => UniqueModal.Create(
            type: ModalType.Social,
            size: Modal.Size.LG,
            overlay: State.overlay,
            content: Content.Create(onOverlay: Sappy.SetOverlay));

        [SapTarget]
        private void SetOverlay(Element v) => SetOverlay((ModalOverlay)v);
    }

    [RishValueType]
    public struct SocialModalState
    {
        public ModalOverlay overlay;
    }
}