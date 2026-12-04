using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerUsernameModal : RishElement
    {
        protected override Element Render() => UniqueModal.Create(
            title: "Welcome",
            type: ModalType.SetPlayerNickname,
            size: Modal.Size.MD,
            content: Content.Create(),
            draggable: false,
            hideCloseButton: true,
            alwaysOnTop: true);
    }
}