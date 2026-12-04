using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class BuildingLabels
    {
        public partial class PlayerHousingLabel : RishElement<PlayerHousingLabelProps, PlayerHousingLabelState>, IMountingListener, IPropsListener<PlayerHousingLabelProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert += Sappy.PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete += Sappy.PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate += Sappy.PlayerHousingState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert -= Sappy.PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete -= Sappy.PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate -= Sappy.PlayerHousingState_OnUpdate;
            }

            void IPropsListener<PlayerHousingLabelProps>.PropsDidChange(PlayerHousingLabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                SetupStaticData();
                Setup(BuildingNicknameState.Get(Props.entityId));
                Setup(PlayerHousingState.Get(Props.entityId));
            }
            void IPropsListener<PlayerHousingLabelProps>.PropsWillChange() { }

            protected override Element Render() => State.title.IsEmpty
                ? Element.Null
                : WorldLabel.Create(
                    entityId: Props.entityId,
                    show: Props.show,
                    content: new WorldLabelContent
                    {
                        title = State.title,
                        detail1 = State.isHouse ? "Your house" : null,
                        greenDetail1 = true
                    });

            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.RowEventHandler))]
            private void BuildingNicknameState_OnInsert(EventContext context, BuildingNicknameState row)
            {
                if (row.EntityId != Props.entityId) return;

                Setup(row);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.UpdateEventHandler))]
            private void BuildingNicknameState_OnUpdate(EventContext context, BuildingNicknameState oldRow, BuildingNicknameState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerHousingState>.RowEventHandler))]
            private void PlayerHousingState_OnInsert(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup(row);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerHousingState>.RowEventHandler))]
            private void PlayerHousingState_OnDelete(EventContext context, PlayerHousingState row)
            {
                if (row.EntityId != Player.LocalEntityId) return;

                Setup((PlayerHousingState)null);
            }
            [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerHousingState>.UpdateEventHandler))]
            private void PlayerHousingState_OnUpdate(EventContext context, PlayerHousingState oldRow, PlayerHousingState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void SetupStaticData()
            {
                string name;
                if (BuildingState.TryGet(Props.entityId, out var state) && BuildingDesc.TryGet(state.BuildingDescriptionId, out var desc))
                {
                    name = desc.Name;
                }
                else
                {
                    name = null;
                }

                SetName(name);
            }
            private void Setup(BuildingNicknameState state) => SetNickname(state?.Nickname);
            private void Setup(PlayerHousingState state) => SetIsHouse(state?.EntranceBuildingEntityId == Props.entityId);
        }

        [RishValueType]
        public struct PlayerHousingLabelProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct PlayerHousingLabelState
        {
            public RishString name;
            public RishString nickname;

            public bool isHouse;

            public RishString title => nickname.IsEmpty ? name : nickname;
        }
    }
}