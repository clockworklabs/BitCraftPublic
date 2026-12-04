using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TravelerLabels
    {
        public partial class Label : RishElement<LabelProps, LabelState>, IMountingListener, IPropsListener<LabelProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.NpcState.OnUpdate += Sappy.NpcState_OnUpdate;
                VisibleEntityManager.OnNPCSpawned += Sappy.VisibleEntityManager_OnNPCSpawned;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.NpcState.OnUpdate -= Sappy.NpcState_OnUpdate;
                VisibleEntityManager.OnNPCSpawned -= Sappy.VisibleEntityManager_OnNPCSpawned;
            }

            void IPropsListener<LabelProps>.PropsDidChange(LabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(NpcState.Get(Props.entityId));
                Setup(MainSceneController.Shared.VisibleEntityManager.Npcs.GetValueOrDefault(Props.entityId));
            }
            void IPropsListener<LabelProps>.PropsWillChange() { }

            protected override Element Render() => State.name.IsEmpty
                ? Element.Null
                : WorldLabel.Create(
                    entityId: Props.entityId,
                    show: Props.show,
                    content: new WorldLabelContent
                    {
                        title = State.name,
                        icon = State.icon
                    },
                    yOffset: State.yOffset);

            private void Setup(NpcState npcState)
            {
                var npcDesc = npcState != null ? SpacetimeService.conn.Db.NpcDesc.NpcType.Find((int)npcState.NpcType) : null;
                if (npcDesc == null)
                {
                    SetName(default(RishString));
                    return;
                }

                SetName(npcDesc.Name);
                SetIcon(npcDesc.IconAddress);
            }

            private void Setup(NpcEntity npcEntity)
            {
                var worldLabelAnchor = npcEntity != null ? npcEntity.GetComponentInChildren<WorldLabelAnchor>() : null;

                SetYOffset(worldLabelAnchor != null ? worldLabelAnchor.YOffset : 5f);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, NpcState>.UpdateEventHandler))]
            private void NpcState_OnUpdate(EventContext context, NpcState oldRow, NpcState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget]
            private void VisibleEntityManager_OnNPCSpawned(NpcEntity npcEntity)
            {
                if (npcEntity.EntityId != Props.entityId) return;

                Setup(npcEntity);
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
            public RishString name;
            public RishString icon;
            public float yOffset;
        }
    }
}