using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal : RishElement<CraftingModalProps, CraftingModalState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            PopupEvents.RaiseOpenEvent(PopupType.CraftingWindow);
        }
        void IMountingListener.ElementWillUnmount()
        {
            PopupEvents.RaiseCloseEvent(PopupType.CraftingWindow);
        }

        protected override Element Render()
        {
            if (!BuildingState.TryGet(Props.entityId, out var building))
            {
                return Element.Null;
            }

            return InteriorModal.Create(
                entityId: Props.entityId,
                size: Modal.Size.XXXL,
                title: building.Description.Name,
                subtitle: TierFormat.LongName(building.Description.Level),
                overlay: State.overlay,
                content: Content.Create(entityId: Props.entityId, onOverlay: OnOverlay));
        }

        private void OnOverlay(Element value) => SetOverlay(new ModalOverlay { border = 2, content = value });
    }

    [RishValueType]
    public struct CraftingModalProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct CraftingModalState
    {
        public ModalOverlay overlay;
    }
}