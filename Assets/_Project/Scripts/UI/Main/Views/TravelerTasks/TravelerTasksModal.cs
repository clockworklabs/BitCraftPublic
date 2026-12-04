using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal : RishElement<TravelerTasksModalProps, TravelerTasksModalState>
    {
        protected override Element Render() => UniqueModal.Create(
            type: ModalType.TravelerTasks,
            size: Modal.Size.XXL,
            content: Content.Create(initialTravelerType: Props.travelerType, overlayAction: SetOverlay),
            overlay: State.overlay);
    }

    [RishValueType]
    public struct TravelerTasksModalProps
    {
        public NpcType travelerType;
    }

    [RishValueType]
    public struct TravelerTasksModalState
    {
        public ModalOverlay overlay;
    }
}