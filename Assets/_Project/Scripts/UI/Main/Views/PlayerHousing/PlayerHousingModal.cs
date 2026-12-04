using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal : RishElement<PlayerHousingModalProps, PlayerHousingModalState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            StateManager.Subscribe(Props.entityId);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => InteriorModal.Create(
            entityId: Props.entityId,
            size: Modal.Size.LG,
            title: "Player Housing",
            overlay: State.overlay,
            content: Content.Create(entityId: Props.entityId, onOverlay: OnOverlay));

        private void OnOverlay(Element content) => SetOverlay(content);
    }

    [RishValueType]
    public struct PlayerHousingModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct PlayerHousingModalState
    {
        public ModalOverlay overlay;
    }
}