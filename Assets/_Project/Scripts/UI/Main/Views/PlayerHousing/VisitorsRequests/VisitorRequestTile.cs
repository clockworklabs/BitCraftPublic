using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class VisitorRequestTile : RishElement<VisitorRequestTileProps, VisitorRequestTileState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(Global.PlayerUsernameState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => SimpleContainer.Create(
                className: "player-housing-request-tile",
                content: HStack.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "align-items-center",
                        "p-4"
                    },
                    gap: 4,
                    children: new Children
                    {
                        H6.Create(className: "flex-grow-1", text: State.username.IsEmpty ? "Loading username..." : State.username, skipI18N: !State.username.IsEmpty),
                        HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(action: Accept, icon: BasicIcons.Check),
                                SmallButton.Create(action: Decline, icon: BasicIcons.Cross, type: SmallButton.Type.Secondary)
                            })
                    }));

            private void Accept() => SpacetimeService.conn.Reducers.PermissionEdit(new PlayerPermissionEditRequest { AllowedEntityId = Props.entityId, OrdainedEntityId = Player.LocalEntityId, Permission = Permission.Visitor, Group = PermissionGroup.Player });
            private void Decline() => SpacetimeService.conn.Reducers.PermissionEdit(new PlayerPermissionEditRequest { AllowedEntityId = Props.entityId, OrdainedEntityId = Player.LocalEntityId, Permission = Permission.OverrideNoAccess, Group = PermissionGroup.Player });

            private void PlayerUsernameState_OnUpdate(Global.EventContext context, Global.PlayerUsernameState oldRow, Global.PlayerUsernameState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(Global.PlayerUsernameState state)
            {
                if (state == null)
                {
                    AsyncSetup();
                    return;
                }

                SetUsername(state.CensoredUsername);
            }

            private async void AsyncSetup()
            {
                var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.entityId}");
                if (results.Length > 0)
                {
                    Setup(results[0]);
                }
            }
        }

        [RishValueType]
        public struct VisitorRequestTileProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct VisitorRequestTileState
        {
            public RishString username;
        }
    }
}