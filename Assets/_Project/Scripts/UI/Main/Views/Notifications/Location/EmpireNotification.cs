using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LocationNotifications
    {
        public partial class EmpireNotification : RishElement<EmpireNotificationProps, EmpireNotificationState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate += OnEmpireUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += OnEmpirePlayerDataUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += OnPlayerUsernameUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpireState.OnUpdate -= OnEmpireUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= OnEmpirePlayerDataUpdate;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= OnPlayerUsernameUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(Global.EmpireState.Get(Props.entityId));
                var emperor = SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(Props.entityId).FirstOrDefault(state => state.IsEmperor);
                Setup(emperor);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => AbstractNotification.Create(
                isLeaving: Props.isLeaving,
                name: I18N.DontLocalize(State.name),
                subtitle: !State.emperorUsername.IsEmpty ? $"Ruled by {{0}}|~{I18N.DontLocalize(State.emperorUsername)}" : default,
                empireEntityId: Props.entityId);

            private void OnEmpireUpdate(Global.EventContext ctx, Global.EmpireState oldValue, Global.EmpireState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnEmpirePlayerDataUpdate(Global.EventContext ctx, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                if (newValue.EmpireEntityId != Props.entityId || !newValue.IsEmperor) return;

                Setup(newValue);
            }
            private void OnPlayerUsernameUpdate(EventContext ctx, PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue.EntityId != State.emperorEntityId) return;

                Setup(newValue.CensoredUsername);
            }

            private void Setup(Global.EmpireState state) => SetName(state?.CensoredName);
            private async void Setup(Global.EmpirePlayerDataState state)
            {
                var entityId = state?.EntityId ?? 0;
                SetEmperorEntityId(entityId);

                string censoredUsername = null;
                if (PlayerUsernameState.TryGet(entityId, out var usernameState))
                {
                    censoredUsername = usernameState.CensoredUsername;
                }
                else
                {
                    var results = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {entityId}");
                    if (results.Length == 0)
                    {
                        UnityEngine.Debug.LogError($"Did not find PlayerUsernameState with id {Props.entityId}");
                        return;
                    }
                    censoredUsername = results[0].CensoredUsername;
                }
                Setup(censoredUsername);
            }
            private void Setup(string censoredUsername) => SetEmperorUsername(censoredUsername);
        }

        [RishValueType]
        public struct EmpireNotificationProps
        {
            public ulong entityId;
            public bool isLeaving;
        }

        [RishValueType]
        public struct EmpireNotificationState
        {
            public RishString name;
            public ulong emperorEntityId;
            public RishString emperorUsername;
        }
    }
}