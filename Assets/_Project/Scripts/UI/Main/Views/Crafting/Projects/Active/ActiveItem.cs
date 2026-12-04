using System;
using BitCraft.Spacetime;
using RishUI;
using Motion;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ActiveItem : RishElement<ActiveItemProps, ActiveItemState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<float> LockTimerId { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += OnProgressiveActionUpdate;
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate += OnPlayerActionUpdate;

                SetLocalPlayerUsername(Player.Local.State.CensoredUsername);
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= OnProgressiveActionUpdate;
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= OnPlayerActionUpdate;

                LockTimerId.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                SetupProgressiveActionState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!CraftingRecipeDesc.TryGet(State.recipeId, out var recipe))
                {
                    return Element.Null;
                }

                var output = recipe.CraftedItemStack;
                var isItem = output.ItemType == ItemType.Item;
                var entity = isItem
                    ? ItemInstance.Create(id: output.ItemId, quantity: output.Quantity * State.craftCount, ignoreItemList: true)
                    : CargoInstance.Create(id: output.ItemId, quantity: output.Quantity * State.craftCount);
                var name = isItem ? ItemDesc.Get(output.ItemId).Name : CargoDesc.Get(output.ItemId).Name;
                var actionsRequired = recipe.ActionsRequired * State.craftCount;
                var done = State.progress >= actionsRequired;

                var inProgress = !done && State.lockRemainingDuration >= 295;

                var progressBar = done
                    ? Element.Null
                    : EffortProgressBar.Create(
                        value: State.progress,
                        total: actionsRequired,
                        paused: !inProgress);

                var state = Props.status switch
                {
                    ProgressiveActionStatus.None => ActiveProjectStatus.State.None,
                    ProgressiveActionStatus.Suspended => ActiveProjectStatus.State.Paused,
                    ProgressiveActionStatus.Active => inProgress ? ActiveProjectStatus.State.Crafting : ActiveProjectStatus.State.Paused,
                    ProgressiveActionStatus.Completed => ActiveProjectStatus.State.Completed
                };

                return ProjectItem.Create(
                    entity: entity,
                    name: name,
                    extraInfo: P.Create(text: Props.status switch
                    {
                        ProgressiveActionStatus.None => string.Empty,
                        ProgressiveActionStatus.Suspended => "Inactive",
                        ProgressiveActionStatus.Active => State.localPlayerUsername,
                        ProgressiveActionStatus.Completed => "Completed"
                    },
                    skipI18N: Props.status == ProgressiveActionStatus.Active),
                    status: ActiveProjectStatus.Create(
                        buildingEntityId: Props.buildingEntityId,
                        entityId: Props.entityId,
                        recipeId: State.recipeId,
                        state: state),
                    hoveredStatus: ActiveProjectStatus.Create(
                        buildingEntityId: Props.buildingEntityId,
                        entityId: Props.entityId,
                        recipeId: State.recipeId,
                        state: state,
                        hovered: true),
                    progressBar: progressBar,
                    inProgress: inProgress,
                    action: Sappy.OnAction);
            }

            [SapTarget]
            private void OnAction() => Props.action?.Invoke(Props.entityId);

            private void OnProgressiveActionUpdate(EventContext dbEvent, ProgressiveActionState oldValue, ProgressiveActionState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                SetupProgressiveActionState(newValue);
            }

            private void OnPlayerActionUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                if (UserPrefs.AutoCloseCraftModal)
                {
                    if (UIState.IsInteriorOpen(Props.buildingEntityId) &&
                        (oldValue.ActionType != PlayerActionType.Craft ||
                          oldValue.LastActionResult != PlayerActionResult.Success) &&
                         newValue.ActionType == PlayerActionType.Craft &&
                         newValue.LastActionResult == PlayerActionResult.Success)
                    {
                        UIState.CloseInterior(Props.buildingEntityId);
                    }
                }
            }

            private void SetupProgressiveActionState() => SetupProgressiveActionState(ProgressiveActionState.Get(Props.entityId));
            private void SetupProgressiveActionState(ProgressiveActionState state)
            {
                if (state == null || state.IsEmpty())
                {
                    SetRecipeId(0);
                    SetProgress(0);
                    SetCraftCount(0);
                    UpdateLockTimer(null);
                    return;
                }

                UpdateLockTimer(state);

                SetRecipeId(state.RecipeId);
                SetProgress(state.Progress);
                SetCraftCount(state.CraftCount);
            }

            private void UpdateLockTimer(ProgressiveActionState state)
            {
                LockTimerId.Stop();
                float remainingDuration;
                if (state != null)
                {
                    remainingDuration = state.GetSecondsUntilInactive();
                }
                else
                {
                    remainingDuration = 0;
                }

                SetLockRemainingDuration(remainingDuration);
                if (remainingDuration > 0)
                {
                    LockTimerId = DoMotion.Tween(GetLockRemainingDuration, SetLockRemainingDuration, 0, remainingDuration, Ease.Linear).OnComplete(SetupProgressiveActionState);
                }
            }

            private float GetLockRemainingDuration() => State.lockRemainingDuration;
        }

        [RishValueType]
        public struct ActiveItemProps
        {
            public ulong entityId;
            public ulong buildingEntityId;
            public ProgressiveActionStatus status;

            public Action<ulong> action;
        }

        [RishValueType]
        public struct ActiveItemState
        {
            public int recipeId;
            public int progress;
            public int craftCount;
            public RishString localPlayerUsername;
            public float lockRemainingDuration;
        }
    }
}