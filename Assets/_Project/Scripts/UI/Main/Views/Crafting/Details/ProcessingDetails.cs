using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProcessingDetails : RishElement<PassiveCraftingDetailsProps, PassiveCraftingDetailsState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<float> QueueTimer { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete += OnPassiveCraftDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate += OnPassiveCraftUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete -= OnPassiveCraftDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate -= OnPassiveCraftUpdate;

                QueueTimer.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                SetupState(PassiveCraftState.Get(Props.entityId));

                if (State.queued)
                {
                    SetQueueTime(0);
                    SetupQueueTime(SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(Props.buildingEntityId).ToArray());
                }
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!CraftingRecipeDesc.TryGet(State.recipeId, out var recipe))
                {
                    return Element.Null;
                }

                var skillRequirements = new RishList<SkillRequirement>();
                foreach (var requirement in recipe.LevelRequirements)
                {
                    skillRequirements.Add(new SkillRequirement
                    {
                        skillId = requirement.SkillId,
                        level = requirement.Level,
                        yield = 1f
                    });
                }

                var toolRequirements = new RishList<ToolRequirement>();
                foreach (var requirement in recipe.ToolRequirements)
                {
                    toolRequirements.Add(new ToolRequirement
                    {
                        toolType = requirement.ToolType,
                        tier = requirement.Level,
                        sufficed = true
                    });
                }

                return Details.Create(
                    recipeId: State.recipeId,
                    skillRequirements: skillRequirements,
                    toolRequirements: toolRequirements,
                    materialsSufficed: true,
                    maxMultiplier: 1,
                    multiplier: 1,
                    status: State.completed
                        ? Details.Status.Completed
                        : Details.Status.InProgress,
                    actionLabel: State.status switch
                    {
                        PassiveCraftStatus.Queued => "Remove",
                        PassiveCraftStatus.Processing => "Scrap Project",
                        PassiveCraftStatus.Complete => "Collect",
                        _ => throw new ArgumentOutOfRangeException()
                    },
                    isActionEnabled: true,
                    isActionSecondary: !State.completed,
                    progress: State.queued
                        ? P.Create(text: $"Est. {{0}} left in queue|~{TimeFormat.Short(State.queueTime)}")
                        : TimerBar.Create(startTimeMs: State.startTimeMs, duration: State.duration, grow: true),
                    action: Sappy.OnAction,
                    backAction: SappyProps.BackAction);
            }

            [SapTarget]
            private void OnAction()
            {
                if (State.empty)
                {
                    return;
                }

                if (State.completed)
                {
                    Collect();
                }
                else if (State.processing)
                {
                    StartScrap();
                }
                else
                {
                    StartRemove();
                }
            }

            private void Collect() => RequestManager.Shared.PlayerPassiveCraftCollect(Props.entityId);
            private void StartScrap()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Scrap Project",
                        message =
                            "This will irreversibly <style=highlight>destroy</style> this project and you will <style=highlight>not</style> be refunded any materials.",
                        submitText = "Scrap Project",
                        showCancel = true,
                        submitAction = CancelOrder
                    });
                }
            }
            private void StartRemove()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Remove from queue",
                        message =
                            "You will be refunded the materials but you will lose your place in queue and will need to wait the current queue time if you restart this project.",
                        submitText = "Remove",
                        showCancel = true,
                        submitAction = CancelOrder
                    });
                }
            }
            private void CancelOrder() => RequestManager.Shared.PlayerPassiveCraftCancel(Props.entityId);

            private void OnPassiveCraftUpdate(EventContext dbEvent, PassiveCraftState oldValue, PassiveCraftState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }
                SetupState(newValue);
            }

            private void OnPassiveCraftDelete(EventContext dbEvent, PassiveCraftState deletedValue)
            {
                if (deletedValue.EntityId == Props.entityId)
                {
                    BackAction();
                }
                else if (State.queued && deletedValue.BuildingEntityId == Props.buildingEntityId && (deletedValue.Status == PassiveCraftStatus.Processing || (ulong)deletedValue.Timestamp.MicrosecondsSinceUnixEpoch < State.timestamp))
                {
                    UpdateQueueTime(-deletedValue.GetRemaining());
                }
            }

            private void SetupState(PassiveCraftState craft)
            {
                if (craft != null)
                {
                    SetRecipeId(craft.RecipeId);
                    SetTimestamp((ulong)craft.Timestamp.MicrosecondsSinceUnixEpoch);
                    SetDuration(CraftingRecipeDesc.Get(craft.RecipeId).TimeRequirement);
                    SetStatus(craft.Status);
                }
                else
                {
                    ResetState();
                }
            }

            private void SetupQueueTime(PassiveCraftState[] states)
            {
                foreach (var state in states)
                {
                    if (state.EntityId >= Props.entityId) continue;
                    UpdateQueueTime(state.GetRemaining());
                }
            }

            private void UpdateQueueTime(float delta)
            {
                QueueTimer.Stop();

                SetQueueTime(State.queueTime + delta);

                if (State.queueTime <= 0)
                {
                    return;
                }

                QueueTimer = DoMotion.Tween(GetQueueTime, SetQueueTime, 0, State.queueTime);
            }

            private float GetQueueTime() => State.queueTime;
        }

        [RishValueType]
        public struct PassiveCraftingDetailsProps
        {
            public ulong entityId;
            public ulong buildingEntityId;

            public Action backAction;
        }

        [RishValueType]
        public struct PassiveCraftingDetailsState
        {
            public int recipeId;
            public float duration;
            public ulong timestamp;

            public PassiveCraftStatus status;

            public float queueTime;

            public bool empty => recipeId <= 0;
            public bool completed => !empty && status == PassiveCraftStatus.Complete;
            public bool processing => !empty && status == PassiveCraftStatus.Processing;
            public bool queued => !empty && status == PassiveCraftStatus.Queued;

            public long startTimeMs => (long)timestamp / 1000;
        }
    }
}