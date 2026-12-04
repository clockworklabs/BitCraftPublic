using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class Friends : RishElement<FriendsProps>
        {
            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    PlayerStatus.Create(),
                    FriendsList.Create(onOverlay: OnOverlay)
                });

            private void OnOverlay(Element v) => Props.onOverlay(v);
        }

        [RishValueType]
        public struct FriendsProps
        {
            public Action<Element> onOverlay;
        }
    }
}