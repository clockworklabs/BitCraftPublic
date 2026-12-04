using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class OwnerUsername : RishElement<OwnerUsernameProps, OwnerUsernameState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(PlayerUsernameState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => H6.Create(text: State.username);

            private void PlayerUsernameState_OnUpdate(EventContext context, PlayerUsernameState oldRow, PlayerUsernameState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(PlayerUsernameState state) => SetUsername(state?.Username);
        }

        [RishValueType]
        public struct OwnerUsernameProps
        {
            public PermissionGroup group;
            public ulong entityId;
        }

        [RishValueType]
        public struct OwnerUsernameState
        {
            public RishString username;
        }
    }
}