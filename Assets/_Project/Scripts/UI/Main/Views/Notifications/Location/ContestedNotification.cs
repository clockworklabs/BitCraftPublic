using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LocationNotifications
    {
        public partial class ContestedNotification : RishElement<ContestedNotificationProps>
        {
            protected override Element Render() => AbstractNotification.Create(
                isLeaving: Props.isLeaving,
                name: "a Contested Area",
                subtitle: "",
                empireEntityId: 0);
        }

        [RishValueType]
        public struct ContestedNotificationProps
        {
            public ulong chunkIndex;
            public bool isLeaving;
        }
    }
}