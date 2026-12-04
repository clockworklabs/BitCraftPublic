using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class BuildingLabels
    {
        public partial class GenericLabel : RishElement<GenericLabelProps, GenericLabelState>, IMountingListener, IPropsListener<GenericLabelProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerNoteState.OnInsert += Sappy.PlayerNoteState_OnInsert;
                SpacetimeService.conn.Db.PlayerNoteState.OnUpdate += Sappy.PlayerNoteState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.conn.Db.PlayerNoteState.OnInsert -= Sappy.PlayerNoteState_OnInsert;
                SpacetimeService.conn.Db.PlayerNoteState.OnUpdate -= Sappy.PlayerNoteState_OnUpdate;
            }

            void IPropsListener<GenericLabelProps>.PropsDidChange(GenericLabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                SetupStaticData();
                Setup(BuildingNicknameState.Get(Props.entityId));
                Setup(PlayerNoteState.Get(Props.entityId));
            }
            void IPropsListener<GenericLabelProps>.PropsWillChange() { }

            protected override Element Render() => State.title.IsEmpty
                ? Element.Null
                : WorldLabel.Create(
                    entityId: Props.entityId,
                    show: Props.show,
                    content: new WorldLabelContent
                    {
                        title = State.title,
                        detail1 = State.message
                    });

            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.RowEventHandler))]
            private void BuildingNicknameState_OnInsert(EventContext ctx, BuildingNicknameState insertedValue)
            {
                if (insertedValue.EntityId != Props.entityId) return;

                Setup(insertedValue);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.UpdateEventHandler))]
            private void BuildingNicknameState_OnUpdate(EventContext ctx, BuildingNicknameState oldValue, BuildingNicknameState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerNoteState>.RowEventHandler))]
            private void PlayerNoteState_OnInsert(EventContext ctx, PlayerNoteState insertedValue)
            {
                if (insertedValue.EntityId != Props.entityId) return;

                Setup(insertedValue);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerNoteState>.UpdateEventHandler))]
            private void PlayerNoteState_OnUpdate(EventContext ctx, PlayerNoteState oldValue, PlayerNoteState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void SetupStaticData()
            {
                string name;
                if (BuildingState.TryGet(Props.entityId, out var state) &&
                    BuildingDesc.TryGet(state.BuildingDescriptionId, out var desc))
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
            private void Setup(PlayerNoteState state) => SetMessage(state?.Text);
        }

        [RishValueType]
        public struct GenericLabelProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct GenericLabelState
        {
            public RishString name;
            public RishString nickname;
            public RishString message;

            public RishString title => nickname.IsEmpty ? name : nickname;
        }
    }
}