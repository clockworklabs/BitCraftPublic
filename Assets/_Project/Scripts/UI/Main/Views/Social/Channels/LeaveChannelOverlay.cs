using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class LeaveChannelOverlay : RishElement<LeaveChannelOverlayProps>
        {
            protected override Element Render() => SimpleConfirmationOverlay.Create(
                title: "Leave Channel",
                text: "Are you sure you want to leave this chat channel?",
                confirmButtonText: "Yes",
                confirmAction: Sappy.Leave,
                cancelAction: SappyProps.Close);

            [SapTarget]
            private void Leave()
            {
                SpacetimeService.global.Reducers.LeaveChatChannel(Props.entityId);
                Close();
            }
        }

        [RishValueType]
        public struct LeaveChannelOverlayProps
        {
            public ulong entityId;
            public Action close;
        }
    }
}