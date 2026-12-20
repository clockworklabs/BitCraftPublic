using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class RemoveFriendOverlay : RishElement<RemoveFriendOverlayProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    className: "social-overlay",
                    gap: 3,
                    children: new Children
                    {
                        H4.Create(className: "text-center", text: "Delete Friend"),
                        P.Create(className: "text-center", text: $"This will revoke {{0}}’s ability to see your status and location as a friend|~{Props.username}"),
                        // TODO: Player container
                        HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: Remove,
                                    irreversible: true,
                                    label: "Remove"),
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    action: Close,
                                    label: "Cancel",
                                    type: SmallButton.Type.Secondary)
                            })
                    });
            }

            private void Remove()
            {
                SpacetimeService.global.Reducers.RemoveFriend(Props.playerEntityId);
                Close();
            }

            private void Close() => Props.close?.Invoke();
        }

        [RishValueType]
        public struct RemoveFriendOverlayProps
        {
            public ulong playerEntityId;
            public RishString username;
            public Action close;
        }
    }
}