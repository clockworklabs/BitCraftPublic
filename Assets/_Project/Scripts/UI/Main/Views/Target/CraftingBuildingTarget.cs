using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class CraftingBuildingTarget : RishElement<CraftingBuildingTargetProps, CraftingBuildingTargetState>, IMountingListener, IPropsListener<CraftingBuildingTargetProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert += OnProgressiveActionInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += OnProgressiveActionUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete += OnProgressiveActionDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert += OnPassiveCraftInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate += OnPassiveCraftUpdate;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete += OnPassiveCraftDelete;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert -= OnProgressiveActionInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= OnProgressiveActionUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete -= OnProgressiveActionDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert -= OnPassiveCraftInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate -= OnPassiveCraftUpdate;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete -= OnPassiveCraftDelete;
            }

            void IPropsListener<CraftingBuildingTargetProps>.PropsDidChange(CraftingBuildingTargetProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                foreach (var state in SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.entityId))
                {
                    if (state.RecipeId <= 0 || state.OwnerEntityId != Player.LocalEntityId) continue;

                    var status = state.GetStatus();
                    if (status == ProgressiveActionStatus.Completed)
                    {
                        IncreaseCompletedCount();
                    }
                    else if (status == ProgressiveActionStatus.Active)
                    {
                        IncreaseActiveCount();
                    }
                    else if (status == ProgressiveActionStatus.Suspended)
                    {
                        IncreaseInactiveCount();
                    }
                }

                foreach (var state in SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(Props.entityId))
                {
                    if (state.RecipeId <= 0 || state.OwnerEntityId != Player.LocalEntityId) continue;

                    if (state.Status == PassiveCraftStatus.Complete)
                    {
                        IncreaseCompletedCount();
                    }
                    else if (state.Status == PassiveCraftStatus.Processing)
                    {
                        IncreaseProcessingCount();
                    }
                }
            }
            void IPropsListener<CraftingBuildingTargetProps>.PropsWillChange() { }

            protected override Element Render() => AbstractTarget.Create(
                entityId: Props.entityId,
                portrait: Props.portrait,
                name: Props.name,
                progressBar: Props.healthBar,
                primaryInfo: Props.primaryInfo,
                secondaryInfo1: new PropertyProps
                {
                    text = State.inactiveCount > 0
                        ? "Paused project waiting"
                        : State.completedCount > 0
                            ? $"{{0}} completed {{1}} ready to be collected|~{State.completedCount}|~{(State.completedCount > 1 ? "projects" : "project")}"
                            : State.processingCount > 0 || State.activeCount > 0
                                ? "Crafting a project"
                                : "Ready to start a project",
                    icon = State.inactiveCount > 0
                        ? BasicIcons.Pause
                        : State.completedCount > 0
                            ? BasicIcons.Store
                            : State.processingCount > 0 || State.activeCount > 0
                                ? BasicIcons.Durability
                                : BasicIcons.Plus
                });

            private void OnProgressiveActionInsert(EventContext _, ProgressiveActionState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId || insertedValue.RecipeId <= 0 || insertedValue.OwnerEntityId != Player.LocalEntityId) return;

                var status = insertedValue.GetStatus();
                if (status == ProgressiveActionStatus.Completed)
                {
                    IncreaseCompletedCount();
                }
                else if (status == ProgressiveActionStatus.Active)
                {
                    IncreaseActiveCount();
                }
                else if (status == ProgressiveActionStatus.Suspended)
                {
                    IncreaseInactiveCount();
                }
            }

            private void OnProgressiveActionUpdate(EventContext _, ProgressiveActionState oldValue, ProgressiveActionState newValue)
            {
                if (newValue.BuildingEntityId != Props.entityId || newValue.OwnerEntityId != Player.LocalEntityId) return;

                var newStatus = newValue.RecipeId > 0 ? newValue.GetStatus() : ProgressiveActionStatus.None;
                var oldStatus = oldValue.RecipeId > 0 ? oldValue.GetStatus() : ProgressiveActionStatus.None;

                if (newStatus == oldStatus) return;

                var newCompleted = newStatus == ProgressiveActionStatus.Completed;
                var newActive = newStatus == ProgressiveActionStatus.Active;
                var newInactive = newStatus == ProgressiveActionStatus.Suspended;
                if (newCompleted)
                {
                    IncreaseCompletedCount();
                }
                else if (newActive)
                {
                    IncreaseActiveCount();
                }
                else if (newInactive)
                {
                    IncreaseInactiveCount();
                }

                var oldCompleted = oldStatus == ProgressiveActionStatus.Completed;
                var oldActive = oldStatus == ProgressiveActionStatus.Active;
                var oldInactive = oldStatus == ProgressiveActionStatus.Suspended;
                if (oldCompleted)
                {
                    DecreaseCompletedCount();
                }
                else if (oldActive)
                {
                    DecreaseActiveCount();
                }
                else if (oldInactive)
                {
                    DecreaseInactiveCount();
                }
            }

            private void OnProgressiveActionDelete(EventContext _, ProgressiveActionState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId || deletedValue.RecipeId <= 0 || deletedValue.OwnerEntityId != Player.LocalEntityId) return;

                var status = deletedValue.GetStatus();
                if (status == ProgressiveActionStatus.Completed)
                {
                    DecreaseCompletedCount();
                }
                else if (status == ProgressiveActionStatus.Active)
                {
                    DecreaseActiveCount();
                }
                else if (status == ProgressiveActionStatus.Suspended)
                {
                    DecreaseInactiveCount();
                }
            }

            private void OnPassiveCraftInsert(EventContext _, PassiveCraftState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId || insertedValue.RecipeId <= 0 || insertedValue.OwnerEntityId != Player.LocalEntityId) return;

                if (insertedValue.Status == PassiveCraftStatus.Complete)
                {
                    IncreaseCompletedCount();
                }
                else if (insertedValue.Status == PassiveCraftStatus.Processing)
                {
                    IncreaseProcessingCount();
                }
            }

            private void OnPassiveCraftUpdate(EventContext _, PassiveCraftState oldValue, PassiveCraftState newValue)
            {
                if (newValue.BuildingEntityId != Props.entityId || newValue.OwnerEntityId != Player.LocalEntityId || newValue.Status == oldValue.Status) return;

                var newCompleted = newValue.RecipeId > 0 && newValue.Status == PassiveCraftStatus.Complete;
                var newProcessing = newValue.RecipeId > 0 && newValue.Status == PassiveCraftStatus.Processing;
                if (newCompleted)
                {
                    IncreaseCompletedCount();
                }
                else if (newProcessing)
                {
                    IncreaseProcessingCount();
                }

                var oldCompleted = oldValue.RecipeId > 0 && oldValue.Status == PassiveCraftStatus.Complete;
                var oldProcessing = oldValue.RecipeId > 0 && oldValue.Status == PassiveCraftStatus.Processing;
                if (oldCompleted)
                {
                    DecreaseCompletedCount();
                }
                else if (oldProcessing)
                {
                    DecreaseProcessingCount();
                }
            }

            private void OnPassiveCraftDelete(EventContext _, PassiveCraftState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId || deletedValue.RecipeId <= 0 || deletedValue.OwnerEntityId != Player.LocalEntityId) return;

                if (deletedValue.Status == PassiveCraftStatus.Complete)
                {
                    DecreaseCompletedCount();
                }
                else if (deletedValue.Status == PassiveCraftStatus.Processing)
                {
                    DecreaseProcessingCount();
                }
            }

            private void IncreaseCompletedCount() => SetCompletedCount(State.completedCount + 1);
            private void DecreaseCompletedCount() => SetCompletedCount(State.completedCount - 1);

            private void IncreaseActiveCount() => SetActiveCount(State.activeCount + 1);
            private void DecreaseActiveCount() => SetActiveCount(State.activeCount - 1);

            private void IncreaseProcessingCount() => SetProcessingCount(State.processingCount + 1);
            private void DecreaseProcessingCount() => SetProcessingCount(State.processingCount - 1);

            private void IncreaseInactiveCount() => SetInactiveCount(State.inactiveCount + 1);
            private void DecreaseInactiveCount() => SetInactiveCount(State.inactiveCount - 1);
        }

        [RishValueType]
        public struct CraftingBuildingTargetProps
        {
            public ulong entityId;
            public Element portrait;
            public RishString name;
            public RishString primaryInfo;
            public Element healthBar;
        }

        [RishValueType]
        public struct CraftingBuildingTargetState
        {
            public int completedCount;
            public int inactiveCount;
            public int activeCount;
            public int processingCount;
        }
    }
}