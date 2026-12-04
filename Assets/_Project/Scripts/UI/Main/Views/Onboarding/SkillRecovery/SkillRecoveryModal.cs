using RishUI;
using System;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SkillRecoveryModal : RishElement
    {
        public static event Action OnDismissed;

        protected override Element Render() => UniqueModal.Create(
            title: "Skills Recovery",
            type: ModalType.SkillRecoveryModal,
            size: Modal.Size.LG,
            content: Content.Create(onDismiss: Sappy.OnDismiss),
            draggable: false,
            hideCloseButton: true,
            alwaysOnTop: true);

        [SapTarget]
        private void OnDismiss() => OnDismissed?.Invoke();
    }
}