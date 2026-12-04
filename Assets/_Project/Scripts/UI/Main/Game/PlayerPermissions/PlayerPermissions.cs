using System;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class PlayerPermissions : RishElement<PlayerPermissionsProps, PlayerPermissionsState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            Setup();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var playerIconAddress =
                Props.permissions.HasFlag(ClaimMemberPermissionsCode.Owner) ? BasicIcons.Crown :
                Props.permissions.HasFlag(ClaimMemberPermissionsCode.CoOwner) ? BasicIcons.LesserCrown :
                Props.permissions.HasFlag(ClaimMemberPermissionsCode.Officer) ? BasicIcons.Armor :
                string.Empty;

            var iconTooltip =
                Props.permissions.HasFlag(ClaimMemberPermissionsCode.Owner) ? "Owner" :
                Props.permissions.HasFlag(ClaimMemberPermissionsCode.CoOwner) ? "Co-owner" :
                Props.permissions.HasFlag(ClaimMemberPermissionsCode.Officer) ? "Officer" :
                string.Empty;

            var usernameClassName = new ClassName
            {
                "themed",
                State.isOnline
                    ? "text-green"
                    : State.isActive
                        ? "text-azure"
                        : "text-azure--3"
            };

            return HStack.Create(
                className: new ClassName { "align-items-center", "text-middle-left", "w-100" },
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            //icon
                            !string.IsNullOrWhiteSpace(playerIconAddress)
                                ? SimpleTooltip.Create(
                                    content: Icon.Create(symbol: playerIconAddress),
                                    text: iconTooltip,
                                    showTip: true)
                                : Element.Null,

                            //name label
                            Player.LocalEntityId == Props.entityId
                                ? H6.Create(className: usernameClassName, text: State.username, skipI18N: true)
                                : P.Create(className: usernameClassName, text: State.username, skipI18N: true)
                        }),

                    FlexibleRTL.Create(className: "flex-grow-1"),

                    //officer auth
                    Div.Create(
                        className: new ClassName
                        {
                            "themed",
                            Props.permissions.HasFlag(ClaimMemberPermissionsCode.Officer)
                                ? "text-azure"
                                : "text-azure--3",
                        },
                        children: SimpleTooltip.Create(
                            content: Icon.Create(
                                size: 2,
                                symbol: BasicIcons.Armor),
                            text: "Officer",
                            showTip: true)),
                    Div.Create(
                        className: new ClassName
                        {
                            "themed",
                            Props.permissions.HasFlag(ClaimMemberPermissionsCode.StorageAuthorization)
                                ? "text-azure"
                                : "text-azure--3",
                        },
                        children: SimpleTooltip.Create(
                            content: Icon.Create(
                                size: 2,
                                symbol: BasicIcons.Store),
                            text: "Storage Permissions",
                            showTip: true)),

                    //building auth
                    Div.Create(
                        className: new ClassName
                        {
                            "themed",
                            Props.permissions.HasFlag(ClaimMemberPermissionsCode.BuildingAuthorization)
                                ? "text-azure"
                                : "text-azure--3"
                        },
                        children: SimpleTooltip.Create(
                            content: Icon.Create(
                                size: 2,
                                symbol: BasicIcons.Durability),
                            text: "Build/Deconstruct Permissions",
                            showTip: true))
                });
        }

        private async void Setup()
        {
            try
            {
                var username = SpacetimeService.conn.Db.PlayerUsernameState.EntityId.Find(Props.entityId)?.CensoredUsername ?? await QueryUsername();
                SetUsername(username);

                var visibilityState = await QueryVisibilityState();
                if (visibilityState != null && visibilityState.Visibility is Global.VisibilityType.Friends or Global.VisibilityType.Private)
                {
                    return;
                }

                if (!PlayerActionState.TryGetBase(Props.entityId, out var playerActionState))
                {
                    playerActionState = await QueryPlayerActionState();
                }
                SetupPlayerActionActionState(playerActionState);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogException(ex);
            }
        }

        private async Task<Global.VisibilityState> QueryVisibilityState() => (await SpacetimeService.global.Db.VisibilityState.RemoteQuery($"WHERE entity_id = {Props.entityId}")).FirstOrDefault();

        private async Task<string> QueryUsername() => (await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {Props.entityId}")).FirstOrDefault()?.CensoredUsername;

        private async Task<PlayerActionState> QueryPlayerActionState() => (await SpacetimeService.conn.Db.PlayerActionState.RemoteQuery($"WHERE entity_id = {Props.entityId}")).FirstOrDefault(x => x.Layer == PlayerActionLayer.Base);

        private void OnPlayerUpdate(EventContext dbEvent, PlayerUsernameState oldValue, PlayerUsernameState newValue)
        {
            if (newValue.EntityId != Props.entityId)
            {
                return;
            }

            SetUsername(newValue.CensoredUsername);
        }

        private void SetupPlayerActionActionState(PlayerActionState state)
        {
            if (state == null)
            {
                SetIsOnline(false);
                SetIsActive(false);
                return;
            }

            var startTime = state.StartTime;
            SetIsOnline(startTime > ServerTime.CurrentTime - TimeSpan.FromMinutes(30).TotalMilliseconds);
            SetIsActive(startTime > ServerTime.CurrentTime - TimeSpan.FromDays(7).TotalMilliseconds);
        }
    }

    [RishValueType]
    public struct PlayerPermissionsProps
    {
        public ulong entityId;
        public ClaimMemberPermissionsCode permissions;
    }

    [RishValueType]
    public struct PlayerPermissionsState
    {
        public RishString username;
        public bool isOnline;
        public bool isActive;
    }
}