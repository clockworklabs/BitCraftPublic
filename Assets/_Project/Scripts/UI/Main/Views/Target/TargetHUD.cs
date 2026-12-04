using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD : RishElement<NoProps, TargetHUDState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            UIState.OnPlayerTargetChanged += OnTarget;
            SpacetimeService.conn.Db.MobileEntityState.OnDelete += MobileEntityState_OnDelete;
            SpacetimeService.conn.Db.LocationState.OnDelete += LocationState_OnDelete;
        }

        private void LocationState_OnDelete(EventContext context, LocationState row)
        {
            if (State.entityId == row.EntityId)
            {
                SetEntityId(0);
            }
        }

        private void MobileEntityState_OnDelete(EventContext context, MobileEntityState row)
        {
            if (State.entityId == row.EntityId)
            {
                SetEntityId(0);
            }
        }

        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnPlayerTargetChanged -= OnTarget;
            SpacetimeService.conn.Db.MobileEntityState.OnDelete -= MobileEntityState_OnDelete;
            SpacetimeService.conn.Db.LocationState.OnDelete -= LocationState_OnDelete;
        }

        protected override Element Render()
        {
            if (State.entityId == 0) return Element.Null;

            Element content;
            if (ResourceState.TryGet(State.entityId, out _))
            {
                content = ResourceTarget.Create(entityId: State.entityId);
            }
            else if (PlaceableState.TryGet(State.entityId, out _))
            {
                content = PlaceableTarget.Create(entityId: State.entityId);
            }
            else if (BuildingState.TryGet(State.entityId, out var building))
            {
                if (building.Description.HasCategory(BuildingCategory.Portal))
                {
                    return null;
                }
                if (building.Description.HasCategory(BuildingCategory.AncientRuins))
                {
                    return null;
                }
                if (building.Description.HasCategory(BuildingCategory.ClaimTotem))
                {
                    return null;
                }

                content = BuildingTarget.Create(entityId: State.entityId);
            }
            else if (EnemyState.TryGet(State.entityId, out _))
            {
                content = EnemyTarget.Create(entityId: State.entityId);
            }
            else if (ProjectSiteState.TryGet(State.entityId, out _))
            {
                content = ConstructionSiteTarget.Create(entityId: State.entityId);
            }
            else if (DeployableCollectibleState.TryGet(State.entityId, out _))
            {
                content = DeployableTarget.Create(entityId: State.entityId);
            }
            else if (PlayerState.TryGet(State.entityId, out _))
            {
                content = PlayerTarget.Create(entityId: State.entityId);
            }
            else if (NpcState.TryGet(State.entityId, out _))
            {
                content = TravelerTarget.Create(entityId: State.entityId);
            }
            else if (DroppedInventoryState.TryGet(State.entityId, out _))
            {
                content = PouchTarget.Create(entityId: State.entityId);
            }
            else
            {
                return Element.Null;
            }

            return Div.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "pointer-ignore"
                },
                children: content);
        }

        private void OnTarget() => SetEntityId(UIState.PlayerTarget);
    }

    [RishValueType]
    public struct TargetHUDState
    {
        public ulong entityId;
    }
}