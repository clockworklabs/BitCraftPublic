using System;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class MutedItem : RishElement<MutedItemProps>
        {
            protected override Element Render() => ListItem.Create(
                // prefixData: // TODO: Player portrait,
                title: Props.username,
                actions: new Children
                {
                    SmallButton.Create(action: Report, icon: BasicIcons.Exclaim),
                    SmallButton.Create(action: Unmute, icon: BasicIcons.Cross)
                });

            private void Report()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new PlayerReport.Takeover
                    {
                        entityId = Props.entityId,
                        reportContextTypeCode = ReportContextTypeCode.Player
                    });
                }
            }

            private void Unmute() => BlockedPlayers.Unblock(Props.entityId);
        }

        [RishValueType]
        public struct MutedItemProps : IComparable<MutedItemProps>
        {
            public ulong entityId;
            public RishString username;

            int IComparable<MutedItemProps>.CompareTo(MutedItemProps other)
            {
                return string.Compare(username.value, other.username.value, StringComparison.Ordinal);
            }
        }
    }
}