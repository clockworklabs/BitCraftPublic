using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ActiveDetails : RishElement<ActiveCraftingDetailsProps, ActiveCraftingDetailsState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert += ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += ProgressiveActionState_OnUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete += ProgressiveActionState_OnDelete;
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceState_OnUpdate;
                SpacetimeService.conn.Db.MountingState.OnInsert += MountingState_OnInsert;
                SpacetimeService.conn.Db.MountingState.OnDelete += MountingState_OnDelete;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnInsert += PublicProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnDelete += PublicProgressiveActionState_OnDelete;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert -= ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= ProgressiveActionState_OnUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete -= ProgressiveActionState_OnDelete;
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= PlayerActionState_OnUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceState_OnUpdate;
                SpacetimeService.conn.Db.MountingState.OnInsert -= MountingState_OnInsert;
                SpacetimeService.conn.Db.MountingState.OnDelete -= MountingState_OnDelete;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnInsert -= PublicProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnDelete -= PublicProgressiveActionState_OnDelete;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupRequirements();
                SetupProgress(ProgressiveActionState.Get(Props.entityId));
                SetupLocalCrafting(PlayerActionState.GetBaseLayer(Player.LocalEntityId));
                SetupPlayerCount();
                SetupIsPublic();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!CraftingRecipeDesc.TryGet(State.recipeId, out var recipe))
                {
                    return Element.Null;
                }

                var actionsRequired = recipe.ActionsRequired * State.craftCount;

                var done = State.progress >= actionsRequired;
                var inProgress = State.isLocalPlayerCrafting;

                var canCraft = true;
                foreach (var requirement in State.skillRequirements)
                {
                    if (requirement.yield == 0f)
                    {
                        canCraft = false;
                        break;
                    }
                }
                if (canCraft)
                {
                    foreach (var requirement in State.toolRequirements)
                    {
                        if (!requirement.sufficed)
                        {
                            canCraft = false;
                            break;
                        }
                    }
                }

                var status = done
                    ? Details.Status.Completed
                    : inProgress
                        ? Details.Status.InProgress
                        : Details.Status.Paused;

                return Details.Create(
                    entityId: Props.buildingEntityId,
                    recipeId: State.recipeId,
                    existingProgress: State.progress,
                    skillRequirements: State.skillRequirements,
                    toolRequirements: State.toolRequirements,
                    materialsSufficed: true,
                    maxMultiplier: State.craftCount,
                    multiplier: State.craftCount,
                    playerCount: State.playerCount,
                    status: status,
                    actionLabel: status switch
                    {
                        Details.Status.Completed => "Collect",
                        Details.Status.InProgress => "Pause",
                        _ => "Resume"
                    },
                    progress: EffortProgressBar.Create(value: State.progress, total: actionsRequired),
                    isActionEnabled: status switch
                    {
                        Details.Status.Completed => State.lockingId == Player.LocalEntityId,
                        _ => canCraft
                    },
                    secondaryActionLabel: State.lockingId == Player.LocalEntityId && (status == Details.Status.Paused || (!canCraft && status != Details.Status.Completed))
                        ? "Cancel Craft"
                        : null,
                    isPublic: !done && State.lockingId == Player.LocalEntityId ? State.isPublic : null,
                    action: Sappy.DoAction,
                    secondaryAction: Sappy.OnCancelAction,
                    backAction: SappyProps.BackAction,
                    setPublicAction: Sappy.OnSetPublic);
            }

            [SapTarget]
            private void DoAction()
            {
                if (State.empty)
                {
                    return;
                }

                if (!CraftingRecipeDesc.TryGet(State.recipeId, out var recipe))
                {
                    return;
                }

                var actionsRequired = recipe.ActionsRequired * State.craftCount;
                var done = State.progress >= actionsRequired;
                if (done)
                {
                    Collect();
                }
                else if (State is { ongoing: true, isLocalPlayerCrafting: true })
                {
                    Pause();
                }
                else
                {
                    Continue();
                }
            }

            [SapTarget]
            private void OnCancelAction()
            {
                if (State.empty)
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Cancel Project Early",
                        message = "Are you sure you want to cancel this project?\n\nYou will receive the results of what was completed and the inputs refunded for what wasn't started. <style=highlight>Anything in progress will be lost</style>.",
                        submitText = "Scrap Project",
                        showCancel = true,
                        submitAction = () =>
                        {
                            RequestManager.Shared.CancelCraft(Props.entityId);
                        }
                    });
                }
            }

            private void Collect() => RequestManager.Shared.CollectCraft(Props.entityId, State.recipeId);

            private void Continue()
            {
                RequestManager.Shared.ContinueCraft(Props.entityId);
            }

            private static void Pause() => RequestManager.Shared.PlayerCancel();

            [SapTarget]
            private void OnSetPublic(bool value) => RequestManager.Shared.SetCraftPublic(Props.entityId, value);

            private void ProgressiveActionState_OnUpdate(EventContext dbEvent, ProgressiveActionState oldValue, ProgressiveActionState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                if (newValue.RecipeId == 0)
                {
                    BackAction();
                    return;
                }

                SetupProgress(newValue);
            }

            private void ProgressiveActionState_OnInsert(EventContext dbEvent, ProgressiveActionState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.buildingEntityId) return;
                SetupPlayerCount();
            }


            private void ProgressiveActionState_OnDelete(EventContext dbEvent, ProgressiveActionState deletedValue)
            {
                if (deletedValue.EntityId != Props.entityId) return;

                SetupPlayerCount();
                BackAction();
            }

            private void PlayerActionState_OnUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId || newValue.Layer != PlayerActionLayer.Base) return;

                //close craft window on start/continue craft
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

                SetupLocalCrafting(newValue);
            }

            private void InventoryState_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId) return;

                SetupRequirements();
            }

            private void ExperienceState_OnUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId) return;

                SetupRequirements();
            }

            private void MountingState_OnDelete(EventContext context, MountingState row)
            {
                if (row.EntityId == Player.LocalEntityId) { Dirty(); }
            }

            private void MountingState_OnInsert(EventContext context, MountingState row)
            {
                if (row.EntityId == Player.LocalEntityId) { Dirty(); }
            }

            private void PublicProgressiveActionState_OnInsert(EventContext context, PublicProgressiveActionState row)
            {
                if (row.EntityId == Props.entityId)
                {
                    SetIsPublic(true);
                }
            }

            private void PublicProgressiveActionState_OnDelete(EventContext context, PublicProgressiveActionState row)
            {
                if (row.EntityId == Props.entityId)
                {
                    SetIsPublic(false);
                }
            }

            private void SetupLocalCrafting(PlayerActionState playerAction)
            {
                SetIsLocalPlayerCrafting(playerAction.Target == Props.buildingEntityId && playerAction.ActionType == PlayerActionType.Craft && playerAction.LastActionResult == PlayerActionResult.Success && playerAction.RecipeId == State.recipeId);
            }

            private void SetupPlayerCount()
            {
                SetPlayerCount(SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.buildingEntityId).Count(p => p.OwnerEntityId == Player.LocalEntityId));
            }

            private void SetupIsPublic()
            {
                SetIsPublic(SpacetimeService.conn.Db.PublicProgressiveActionState.EntityId.Find(Props.entityId) != null);
            }

            private void SetupProgress(ProgressiveActionState progressiveAction)
            {
                int recipeId, progress, craftCount;
                ulong lockingId;
                if (progressiveAction == null || progressiveAction.IsEmpty())
                {
                    recipeId = 0;
                    progress = 0;
                    craftCount = 0;
                    lockingId = 0;
                }
                else
                {
                    recipeId = progressiveAction.RecipeId;
                    progress = progressiveAction.Progress;
                    craftCount = progressiveAction.CraftCount;
                    lockingId = (ulong)progressiveAction.LockExpiration.MicrosecondsSinceUnixEpoch > (ulong)ServerTime.CurrentTime * 1000 ? progressiveAction.OwnerEntityId : 0;
                }

                SetRecipeId(recipeId);
                SetProgress(progress);
                SetCraftCount(craftCount);
                SetLockingId(lockingId);
            }

            private void SetupRequirements()
            {
                if (!ProgressiveActionState.TryGet(Props.entityId, out var project) || !CraftingRecipeDesc.TryGet(project.RecipeId, out var recipe))
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    var skillRequirements = new RishList<SkillRequirement>();
                    foreach (var requirement in recipe.LevelRequirements)
                    {
                        skillRequirements.Add(new SkillRequirement
                        {
                            skillId = requirement.SkillId,
                            level = requirement.Level,
                            yield = YieldCalculator.GetYield(requirement, Player.Local.Experience.ExperienceStacks),
                        });
                    }
                    SetSkillRequirements(skillRequirements);

                    var toolRequirements = new RishList<ToolRequirement>();
                    foreach (var requirement in recipe.ToolRequirements)
                    {
                        var sufficed = RecipeUtils.MeetsToolRequirement(requirement, Player.Local.State);
                        toolRequirements.Add(new ToolRequirement
                        {
                            toolType = requirement.ToolType,
                            tier = requirement.Level,
                            sufficed = sufficed
                        });
                    }
                    SetToolRequirements(toolRequirements);
                }
            }
        }

        [RishValueType]
        public struct ActiveCraftingDetailsProps
        {
            public ulong entityId;
            public ulong buildingEntityId;

            public Action backAction;
        }

        [RishValueType]
        public struct ActiveCraftingDetailsState
        {
            public int recipeId;
            public int progress;
            public int playerCount;
            public int craftCount;
            public ulong lockingId;

            public bool isLocalPlayerCrafting;
            public bool isPublic;

            public RishList<SkillRequirement> skillRequirements;
            public RishList<ToolRequirement> toolRequirements;

            public bool empty => recipeId <= 0;
            public bool ongoing => lockingId > 0;
            public bool locked => ongoing && lockingId != Player.LocalEntityId;
        }
    }
}