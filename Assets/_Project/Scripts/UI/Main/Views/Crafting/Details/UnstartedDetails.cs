using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class UnstartedDetails : RishElement<UnstartedCraftingDetailsProps, UnstartedCraftingDetailsState>, IMountingListener, IPropsListener<UnstartedCraftingDetailsProps>
        {
            private TweenAnimationId<float> _timerId;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
            }

            void IPropsListener<UnstartedCraftingDetailsProps>.PropsDidChange(UnstartedCraftingDetailsProps? prev)
            {
                if (Props.activeCrafting)
                {
                    _timerId.Stop();
                    SetupNextLockExpiration();  // It might be possible to start a project once an active lock expires on the building
                    SpacetimeService.conn.Db.ProgressiveActionState.OnInsert += ProgressiveActionState_OnInsert;
                    SpacetimeService.conn.Db.ProgressiveActionState.OnDelete += ProgressiveActionState_OnDelete;
                    SpacetimeService.conn.Db.BuildingState.OnUpdate += OnBuildingUpdate;
                    SpacetimeService.conn.Db.ClaimState.OnUpdate += OnClaimDescriptionUpdate;
                }
                else
                {
                    SpacetimeService.conn.Db.PassiveCraftState.OnInsert += OnPassiveCraftInsert;
                    SpacetimeService.conn.Db.PassiveCraftState.OnDelete += OnPassiveCraftDelete;
                    UpdateCompletionTime();
                }

                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.entityId == Props.entityId && prevValue.functionType == Props.functionType &&
                        prevValue.inventoryIndex == Props.inventoryIndex && prevValue.recipeId == Props.recipeId)
                    {
                        return;
                    }

                    if (prev.Value.recipeId != Props.recipeId)
                    {
                        SetMultiplier(1);
                    }
                }

                if (Props.activeCrafting)
                {
                    SetupActivePlayerCount();
                    SetupClaimEntityId();
                    SetupActiveFreeProjects();
                    var claim = SpacetimeService.conn.Db.ClaimState.EntityId.Find(State.claimEntityId);
                    SetupActivePlayerLimit(claim);
                    SetIsPublic(UserPrefs.AlwaysEnableAcceptHelpForNewCrafts);
                }
                else
                {
                    SetupProcessingPlayerCount();
                    SetupProcessingPlayerLimit();
                }

                var recipe = CraftingRecipeDesc.Get(Props.recipeId);
                SetupMaxMultiplier(recipe, InventoryState.GetNearbyPlayerInventories(Player.Local, BuildingState.Get(Props.entityId)).ToArray());
                SetupRequirements(recipe);
            }

            void IPropsListener<UnstartedCraftingDetailsProps>.PropsWillChange()
            {
                _timerId.Stop();
                if (Props.activeCrafting)
                {
                    SpacetimeService.conn.Db.ProgressiveActionState.OnInsert -= ProgressiveActionState_OnInsert;
                    SpacetimeService.conn.Db.ProgressiveActionState.OnDelete -= ProgressiveActionState_OnDelete;
                    SpacetimeService.conn.Db.BuildingState.OnUpdate -= OnBuildingUpdate;
                    SpacetimeService.conn.Db.ClaimState.OnUpdate -= OnClaimDescriptionUpdate;
                }
                else
                {
                    SpacetimeService.conn.Db.PassiveCraftState.OnInsert -= OnPassiveCraftInsert;
                    SpacetimeService.conn.Db.PassiveCraftState.OnDelete -= OnPassiveCraftDelete;
                }
            }

            private void SetupNextLockExpiration()
            {
                var activeCrafts = SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.entityId).Where(p => p.GetStatus() == ProgressiveActionStatus.Active);
                if (activeCrafts.Count() > 0)
                {
                    var expiration = activeCrafts.Min(p => p.LockExpiration);
                    var remainingLockDuration = ((ulong)expiration.MicrosecondsSinceUnixEpoch - (ulong)ServerTime.CurrentTime * 1000) / 1000000f;
                    SetRemainingLockDuration(remainingLockDuration);
                    _timerId = DoMotion.Tween(GetRemainingLockDuration, SetRemainingLockDuration, 0, remainingLockDuration, Ease.Linear).OnComplete(OnLockExpired);
                }
            }

            private void OnLockExpired()
            {
                SetupActiveFreeProjects();
                SetupActivePlayerCount();
            }
            private float GetRemainingLockDuration() => State.remainingLockDuration;

            private int GetRealMaxMultiplier()
            {
                // Not sure why this isn't part of SetupMaxMultiplier() but I'd rather not change too much things
                return Mathf.Min(
                    State.maxMultiplier,
                    State.playerLimit.HasValue
                        ? Props.activeCrafting
                            ? State.playerLimit.Value > State.playerCount
                                ? int.MaxValue
                                : 0
                            : State.playerLimit.Value - State.playerCount
                        : int.MaxValue);
            }

            protected override Element Render()
            {
                var recipe = CraftingRecipeDesc.Get(Props.recipeId);

                var building = BuildingState.Get(Props.entityId);

                var canCraft = RecipeUtils.CanBeCrafted(recipe, Player.Local, building, State.multiplier, State.isPublic ?? false); // TODO: This is using Game State and should be moved to State
                if ((State.playerLimit.HasValue && State.playerCount >= State.playerLimit.Value) || State.activeFreeProjectsCount is <= 0)
                {
                    canCraft = false;
                }

                var maxMultiplier = GetRealMaxMultiplier();

                return Details.Create(
                    entityId: Props.entityId,
                    recipeId: Props.recipeId,
                    skillRequirements: State.skillRequirements,
                    toolRequirements: State.toolRequirements,
                    extraRequirements: State.extraRequirements,
                    materialsSufficed: State.materialsSufficed,
                    materialsFromDeployable: State.materialsFromDeployable,
                    playerCount: State.playerCount,
                    playerLimit: State.playerLimit,
                    availableSlots: State.activeFreeProjectsCount,
                    maxMultiplier: maxMultiplier,
                    multiplier: State.multiplier,
                    actionLabel: "Craft",
                    isActionEnabled: canCraft,
                    isPublic: State.isPublic,
                    action: Sappy.Craft,
                    backAction: SappyProps.BackAction,
                    onMultiplier: Sappy.SetMultiplier,
                    setPublicAction: Sappy.SetIsPublic);
            }

            [SapTarget]
            private void Craft()
            {
                var recipeId = Props.recipeId;
                if (!CraftingRecipeDesc.TryGet(recipeId, out var recipe))
                {
                    return;
                }

                if (recipe.IsPassive)
                {
                    for (var i = 0; i < State.multiplier; i++)
                    {
                        RequestManager.Shared.PlayerPassiveCraftQueue(recipeId, Props.entityId);
                    }

                    BackAction();
                }
                else
                {
                    RequestManager.Shared.StartCraft(recipeId, Props.entityId, State.multiplier, State.isPublic ?? false);
                    BackAction();
                }

                if (UserPrefs.AutoCloseCraftModal)
                {
                    if (UIState.IsInteriorOpen(Props.entityId))
                    {
                        UIState.CloseInterior(Props.entityId);
                    }
                }

            }

            private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                var inventories = InventoryState.GetNearbyPlayerInventories(Player.Local, BuildingState.Get(Props.entityId)).ToArray();
                if (inventories.All(x => x.EntityId != newValue.EntityId))
                {
                    return;
                }

                var recipe = CraftingRecipeDesc.Get(Props.recipeId);
                SetupMaxMultiplier(recipe, inventories);
                SetupRequirements(recipe);
            }

            private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupRequirements();
            }

            private void ProgressiveActionState_OnDelete(EventContext dbEvent, ProgressiveActionState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId || deletedValue.FunctionType != Props.functionType)
                {
                    return;
                }
                SetupActiveFreeProjects();
                SetupActivePlayerCount();
            }

            private void ProgressiveActionState_OnInsert(EventContext dbEvent, ProgressiveActionState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId || insertedValue.FunctionType != Props.functionType)
                {
                    return;
                }
                SetupActiveFreeProjects();
                SetupActivePlayerCount();
            }

            private void OnBuildingUpdate(EventContext dbEvent, BuildingState oldValue, BuildingState newValue)
            {
                if (newValue.EntityId != Props.entityId || oldValue.ClaimEntityId == newValue.ClaimEntityId)
                {
                    return;
                }

                SetClaimEntityId(newValue.ClaimEntityId);
            }

            private void SetClaimEntityId(ulong entityId)
            {
                RishSetClaimEntityId(entityId);

                SetupActivePlayerLimit(ClaimState.Get(entityId));
            }

            private void OnClaimDescriptionUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
            {
                if (newValue.EntityId != State.claimEntityId)
                {
                    return;
                }

                SetupActivePlayerLimit(newValue);
            }

            private void OnPassiveCraftInsert(EventContext dbEvent, PassiveCraftState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId || insertedValue.OwnerEntityId != Player.LocalEntityId) return;

                SetPlayerCount(State.playerCount + 1);
                UpdateCompletionTime();
            }
            private void OnPassiveCraftDelete(EventContext dbEvent, PassiveCraftState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId || deletedValue.OwnerEntityId != Player.LocalEntityId) return;

                SetPlayerCount(State.playerCount - 1);
                UpdateCompletionTime();
            }

            private void UpdateCompletionTime()
            {
                // PassiveCraftState.GetQueueAndCompletionTime(Props.entityId, Props.recipeId, State.multiplier, out var _queueTimer, out var completionTime);
                var completionTime = 0f;
                SetCompletionTime(completionTime);
                var recipe = CraftingRecipeDesc.Get(Props.recipeId);
                SetupRequirements(recipe);
            }

            [SapTarget]
            private void SetMultiplier(int v)
            {
                RishSetMultiplier(v);

                UpdateCompletionTime();
                SetupRequirements();
            }

            private void SetupClaimEntityId() => SetClaimEntityId(BuildingState.Get(Props.entityId)?.ClaimEntityId ?? 0);
            private void SetupActivePlayerLimit(ClaimState state)
            {
                SetupProcessingPlayerLimit();
                /*
                // Does Members have a different limit? I think not.
                if (state == null)
                {
                    SetupProcessingPlayerLimit();   // Active crafts now use the craft limit the same as passive crafts
                }
                else if (state.OwnerPlayerEntityId <= 0)
                {
                    SetupProcessingPlayerLimit();   // Active crafts now use the craft limit the same as passive crafts
                }
                else
                {
                    SetPlayerLimit(null);
                    var localPlayerPermissions = state.GetClaimMemberPermissions(Player.LocalEntityId);
                    SetPlayerLimit((localPlayerPermissions | ClaimMemberPermissionsCode.Member) > 0 ? null : 1);
                }
                */
            }

            private void SetupRequirements() => SetupRequirements(CraftingRecipeDesc.Get(Props.recipeId));
            private void SetupRequirements(CraftingRecipeDesc recipe)
            {
                if (recipe?.LevelRequirements != null)
                {
                    using (ManagedContext.New())
                    {
                        var requirements = new RishList<SkillRequirement>();
                        foreach (var requirement in recipe.LevelRequirements)
                        {
                            var yield = YieldCalculator.GetYield(requirement, Player.Local.Experience.ExperienceStacks);
                            requirements.Add(new SkillRequirement
                            {
                                skillId = requirement.SkillId,
                                level = requirement.Level,
                                yield = yield,
                            });
                        }

                        SetSkillRequirements(requirements);
                    }
                }
                else
                {
                    SetSkillRequirements(RishList<SkillRequirement>.Null);
                }

                if (recipe?.ToolRequirements != null)
                {
                    using (ManagedContext.New())
                    {
                        var requirements = new RishList<ToolRequirement>();
                        foreach (var requirement in recipe.ToolRequirements)
                        {
                            var sufficed = RecipeUtils.MeetsToolRequirement(requirement, Player.Local.State);
                            requirements.Add(new ToolRequirement
                            {
                                toolType = requirement.ToolType,
                                tier = requirement.Level,
                                sufficed = sufficed
                            });
                        }

                        SetToolRequirements(requirements);
                    }
                }
                else
                {
                    SetToolRequirements(RishList<ToolRequirement>.Null);
                }

                if (recipe?.IsPassive ?? false)
                {
                    // var timeRequirement = new ExtraRequirement
                    // {
                    //     icon = BasicIcons.Cog,
                    //     label = "Time to Craft",
                    //     stat = $"Est. {TimeFormat.Short(recipe.TimeRequirement)}"
                    // };
                    // var requirements = new List<ExtraRequirement>();
                    //
                    // if (Props.processingQueueTime > 0)
                    // {
                    //     requirements.Add(new ExtraRequirement
                    //     {
                    //         icon = BasicIcons.Timer,
                    //         label = "Queue Time",
                    //         stat = $"Est. {TimeFormat.Short(Props.processingQueueTime)}"
                    //     });
                    // }
                    // requirements.Add(timeRequirement);
                    // if (State.completionTime != recipe.TimeRequirement)
                    // {
                    //     requirements.Add(new ExtraRequirement
                    //     {
                    //         icon = BasicIcons.Check,
                    //         label = "All ready In",
                    //         stat = $"Est. {TimeFormat.Short(State.completionTime)}"
                    //     });
                    // }
                    // SetExtraRequirements(requirements);
                }
                else
                {
                    SetExtraRequirements(RishList<ExtraRequirement>.Null);
                }

                if (recipe != null)
                {
                    var playerInventory = Player.Local.Inventory;
                    var nearbyDeployableInventories = InventoryState.GetNearbyDeployableInventories(Player.Local, BuildingState.Get(Props.entityId)).ToArray();
                    var materialsSufficed = true;
                    var materialsFromDeployables = false;

                    foreach (var stack in recipe.ConsumedItemStacks)
                    {
                        var required = stack.Quantity * State.multiplier;
                        var playerInventoryQuantity = playerInventory.QuantityOf(stack.ItemType, stack.ItemId);
                        var nearbyDeployablesQuantity = nearbyDeployableInventories.Sum(x => x.QuantityOf(stack.ItemType, stack.ItemId));

                        if (playerInventoryQuantity + nearbyDeployablesQuantity < required)
                        {
                            materialsSufficed = false;
                            materialsFromDeployables = false;
                            break;
                        }

                        if (playerInventoryQuantity < required)
                        {
                            materialsFromDeployables = true;
                        }
                    }

                    SetMaterialsSufficed(materialsSufficed);
                    SetMaterialsFromDeployable(materialsFromDeployables);
                }
                else
                {
                    SetMaterialsSufficed(false);
                    SetMaterialsFromDeployable(false);
                }
            }

            private void SetupMaxMultiplier(CraftingRecipeDesc recipe, InventoryState[] inventories)
            {
                var maxMultiplier = int.MaxValue;
                foreach (var stack in recipe.ConsumedItemStacks)
                {
                    var required = stack.Quantity;
                    var count = inventories.Sum(x => x.QuantityOf(stack.ItemType, stack.ItemId));

                    var possible = Mathf.FloorToInt(count / (float)required);
                    if (possible < maxMultiplier)
                    {
                        maxMultiplier = possible;
                        if (possible <= 0)
                        {
                            break;
                        }
                    }
                }

                SetMaxMultiplier(maxMultiplier);
            }

            private void SetupActiveFreeProjects()
            {
                var freeCount = RecipeUtils.GetFreeSlotsCount(Props.entityId);
                SetActiveFreeProjectsCount(freeCount);
            }
            private void SetupActivePlayerCount()
            {
                var states = SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.entityId).Where(s => s.FunctionType == Props.functionType && s.OwnerEntityId == Player.LocalEntityId);

                SetPlayerCount(states.Count());
            }
            private void SetupProcessingPlayerCount()
            {
                var states = SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(Props.entityId).Where(s => s.OwnerEntityId == Player.LocalEntityId);

                SetPlayerCount(states.Count());
            }
            private void SetupProcessingPlayerLimit()
            {
                int limit;
                if (BuildingState.TryGet(Props.entityId, out var building) && BuildingDesc.TryGet(building.BuildingDescriptionId, out var desc) && desc.HasFunctionType(Props.functionType, out var function))
                {
                    limit = function.ConcurrentCraftsPerPlayer;
                }
                else
                {
                    limit = 0;
                }

                SetPlayerLimit(limit);
            }

            [SapTarget]
            private void SetIsPublic(bool v) => SetIsPublic((bool?)v);
        }

        [RishValueType]
        public struct UnstartedCraftingDetailsProps
        {
            public ulong entityId;
            public int functionType;
            public int inventoryIndex;

            public int recipeId;

            public float processingQueueTime;
            public float allReadyTime;

            public Action backAction;

            public bool activeCrafting => inventoryIndex < 0;
        }

        [RishValueType]
        public struct UnstartedCraftingDetailsState
        {
            public ulong claimEntityId;

            public RishList<SkillRequirement> skillRequirements;
            public RishList<ToolRequirement> toolRequirements;
            public RishList<ExtraRequirement> extraRequirements;
            public bool materialsSufficed;
            public bool materialsFromDeployable;

            public int playerCount;
            public int? playerLimit;
            public int? activeFreeProjectsCount;

            public int multiplier;
            public int maxMultiplier;
            public float remainingLockDuration;

            public float completionTime;
            public bool? isPublic;

            [Default]
            private static UnstartedCraftingDetailsState Default => new()
            {
                multiplier = 1
            };
        }
    }
}