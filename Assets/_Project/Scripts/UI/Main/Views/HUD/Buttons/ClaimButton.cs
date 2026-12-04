using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class ClaimButton : RishElement<NoProps, ClaimButtonState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert += ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete += ClaimMemberState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimMemberState.OnInsert -= ClaimMemberState_OnInsert;
                SpacetimeService.conn.Db.ClaimMemberState.OnDelete -= ClaimMemberState_OnDelete;
            }

            protected override Element Render() => State.isVisible
                ? ModalHUDButton.Create(modal: ModalType.Claims)
                : Element.Null;

            private void ClaimMemberState_OnInsert(EventContext context, ClaimMemberState row)
            {
                if (!State.isVisible && row.PlayerEntityId == Player.LocalEntityId)
                {
                    SetIsVisible(true);
                }
            }

            private void ClaimMemberState_OnDelete(EventContext context, ClaimMemberState row)
            {
                if (State.isVisible && row.PlayerEntityId == Player.LocalEntityId)
                {
                    SetIsVisible(false);
                }
            }
        }

        [RishValueType]
        public struct ClaimButtonState
        {
            public bool isVisible;

            [Default]
            private static ClaimButtonState Default => new()
            {
                isVisible = ClaimState.Enumerator.Any(c => c.Members.Any(cm => cm.PlayerEntityId == Player.LocalEntityId))
            };
        }
    }
}