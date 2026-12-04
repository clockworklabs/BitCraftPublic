using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class DeleteChannelOverlay : RishElement<DeleteChannelOverlayProps>
        {
            protected override Element Render() => SimpleConfirmationOverlay.Create(
                title: "Delete Channel",
                text: "Are you sure you want to delete this chat channel?",
                confirmButtonText: "Yes",
                irreversable: true,
                confirmAction: Sappy.Delete,
                cancelAction: SappyProps.Close);

            [SapTarget]
            private void Delete()
            {
                SpacetimeService.global.Reducers.RemoveChatChannel(Props.entityId);
                Close();
            }
        }

        [RishValueType]
        public struct DeleteChannelOverlayProps
        {
            public ulong entityId;
            public Action close;
        }
    }
}