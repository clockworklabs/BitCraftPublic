using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DeployableLabels
    {
        public partial class Label : RishElement<LabelProps, LabelState>, IMountingListener, IPropsListener<LabelProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.DeployableStateV2.OnUpdate += Sappy.DeployableState_OnUpdate;
                SpacetimeService.conn.Db.MountingState.OnInsert += Sappy.MountingState_OnInsert;
                SpacetimeService.conn.Db.MountingState.OnDelete += Sappy.MountingState_OnDelete;
                SpacetimeService.conn.Db.MountingState.OnUpdate += Sappy.MountingState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.DeployableStateV2.OnUpdate -= Sappy.DeployableState_OnUpdate;
                SpacetimeService.conn.Db.MountingState.OnInsert -= Sappy.MountingState_OnInsert;
                SpacetimeService.conn.Db.MountingState.OnDelete -= Sappy.MountingState_OnDelete;
                SpacetimeService.conn.Db.MountingState.OnUpdate -= Sappy.MountingState_OnUpdate;
            }

            void IPropsListener<LabelProps>.PropsDidChange(LabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(DeployableStateV2.Get(Props.entityId));
                Setup(MountingState.Get(State.ownerEntityId));
            }
            void IPropsListener<LabelProps>.PropsWillChange() { }

            protected override Element Render() => State.mounted || State.ownerEntityId <= 0
                ? Element.Null
                : WorldLabel.Create(
                    entityId: Props.entityId,
                    show: Props.show,
                    content: new WorldLabelContent
                    {
                        title = string.IsNullOrWhiteSpace(State.nickname) || State.nickname == $"{State.ownerUsername}'s {State.name}"
                            ? State.name
                            : State.nickname,
                        detail1 = State.ownerUsername,
                        icon = State.icon,
                        green = State.ownerEntityId == Player.LocalEntityId
                    });

            [SapTarget(typeof(RemoteTableHandle<EventContext, DeployableStateV2>.UpdateEventHandler))]
            private void DeployableState_OnUpdate(EventContext context, DeployableStateV2 oldRow, DeployableStateV2 newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, MountingState>.RowEventHandler))]
            private void MountingState_OnInsert(EventContext context, MountingState row)
            {
                if (row.EntityId != State.ownerEntityId) return;

                Setup(row);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, MountingState>.RowEventHandler))]
            private void MountingState_OnDelete(EventContext context, MountingState row)
            {
                if (row.EntityId != State.ownerEntityId) return;

                Setup(default(MountingState));
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, MountingState>.UpdateEventHandler))]
            private void MountingState_OnUpdate(EventContext context, MountingState oldRow, MountingState newRow)
            {
                if (newRow.EntityId != State.ownerEntityId) return;

                Setup(newRow);
            }

            private void Setup(DeployableStateV2 state)
            {
                if (state == null || !DeployableDesc.TryGet(state.DeployableDescriptionId, out var desc))
                {
                    SetOwnerEntityId(0);
                    return;
                }

                SetName(desc.Name);
                SetNickname(state.Nickname);
                SetIcon(desc.DeployableType.GetIcon());
                SetOwnerEntityId(state.OwnerId);
            }
            private void Setup(MountingState state) => SetMounted((state?.DeployableEntityId ?? 0) == Props.entityId);

            private async void SetOwnerEntityId(ulong value)
            {
                if (value == State.ownerEntityId) return;

                RishSetOwnerEntityId(value);

                string ownerUsername;
                if (value > 0)
                {
                    if (PlayerUsernameState.TryGet(value, out var owner))
                    {
                        ownerUsername = owner.Username;
                    }
                    else
                    {
                        var result = await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery($"WHERE entity_id = {value}");
                        ownerUsername = result.Length > 0 ? result[0].Username : null;
                    }
                }
                else
                {
                    ownerUsername = null;
                }
                SetOwnerUsername(ownerUsername);
            }
        }

        [RishValueType]
        public struct LabelProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct LabelState
        {
            public bool mounted;
            public RishString name;
            public RishString nickname;
            public ulong ownerEntityId;
            public RishString ownerUsername;
            public RishString icon;
        }
    }
}