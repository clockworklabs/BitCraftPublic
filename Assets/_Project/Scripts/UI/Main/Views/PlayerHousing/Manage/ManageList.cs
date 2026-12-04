using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class ManageList : RishElement<ManageListProps, ManageListState>, IMountingListener, IPropsListener<ManageListProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert += PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete += PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate += PlayerHousingState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerHousingState.OnInsert -= PlayerHousingState_OnInsert;
                SpacetimeService.conn.Db.PlayerHousingState.OnDelete -= PlayerHousingState_OnDelete;
                SpacetimeService.conn.Db.PlayerHousingState.OnUpdate -= PlayerHousingState_OnUpdate;
            }

            void IPropsListener<ManageListProps>.PropsDidChange(ManageListProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup();
            }
            void IPropsListener<ManageListProps>.PropsWillChange() { }

            protected override Element Render()
            {
                var children = new Children();
                foreach (var data in State.data)
                {
                    if (Props.search.IsEmpty || data.username.Contains(Props.search, StringComparison.OrdinalIgnoreCase))
                    {
                        children.Add(TenantTile.Create(
                            key: data.entityId,
                            buildingEntityId: Props.entityId,
                            entityId: data.entityId,
                            interaction: TenantTile.InteractionType.Manage,
                            onOverlay: OnOverlay));
                    }
                }

                if (children.Count <= 0)
                {
                    return Empty.Create(className: "flex-grow-1", text: Props.search.IsEmpty ? "There are no houses to manage." : "No houses found.");
                }

                return VScrollView.Create(
                    className: "flex-grow-1",
                    gap: 1,
                    elementsSize: 150,
                    children: children);
            }

            private void OnOverlay(Element value) => Props.onOverlay?.Invoke(value);

            private void PlayerHousingState_OnInsert(EventContext context, PlayerHousingState row)
            {
                if (row.EntranceBuildingEntityId != Props.entityId) return;

                AddHouse(row);
            }
            private void PlayerHousingState_OnDelete(EventContext context, PlayerHousingState row)
            {
                if (row.EntranceBuildingEntityId != Props.entityId) return;

                RemoveHouse(row);
            }
            private void PlayerHousingState_OnUpdate(EventContext context, PlayerHousingState oldRow, PlayerHousingState newRow)
            {
                if (oldRow.EntranceBuildingEntityId == newRow.EntranceBuildingEntityId) return;

                if (oldRow.EntranceBuildingEntityId == Props.entityId)
                {
                    RemoveHouse(oldRow);
                }
                else if (newRow.EntranceBuildingEntityId == Props.entityId)
                {
                    AddHouse(newRow);
                }
            }

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    SetData(SpacetimeService.conn.Db.PlayerHousingState.EntranceBuildingEntityId.Filter(Props.entityId).Select(GetData).ToArray());
                }
            }

            private void AddHouse(PlayerHousingState state)
            {
                using (ManagedContext.New())
                {
                    SetData(new RishList<HouseData> { State.data, GetData(state) });
                }
            }

            private void RemoveHouse(PlayerHousingState state)
            {
                var entityId = state.EntityId;

                using (ManagedContext.New())
                {
                    var result = new RishList<HouseData>();
                    foreach (var data in State.data)
                    {
                        if (data.entityId == entityId) continue;
                        result.Add(data);
                    }

                    SetData(result);
                }
            }

            private static HouseData GetData(PlayerHousingState state)
            {
                var entityId = state.EntityId;
                var usernameState = Global.PlayerUsernameState.Get(entityId);
                return new HouseData { entityId = entityId, username = usernameState?.Username };
            }

            [RishValueType]
            public struct HouseData
            {
                public ulong entityId;
                public RishString username;
            }
        }

        [RishValueType]
        public struct ManageListProps
        {
            public ulong entityId;
            public RishString search;

            [IgnoreComparison]
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct ManageListState
        {
            public RishList<ManageList.HouseData> data;
        }
    }
}