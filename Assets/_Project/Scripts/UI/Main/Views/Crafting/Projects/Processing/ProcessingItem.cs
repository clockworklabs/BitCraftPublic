using System;
using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProcessingItem : RishElement<PassiveCraftingProjectItemProps, PassiveCraftingProjectItemState>, IMountingListener, IPropsListener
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
                Setup(PassiveCraftState.Get(Props.entityId));

                if (State.queued)
                {
                    UpdateQueueTime();
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!CraftingRecipeDesc.TryGet(State.recipeId, out var recipe))
                {
                    return ProjectItem.Create();
                }

                var output = recipe.CraftedItemStack;
                var isItem = output.ItemType == ItemType.Item;
                var entity = isItem
                    ? ItemInstance.Create(id: output.ItemId, quantity: output.Quantity, ignoreItemList: true)
                    : CargoInstance.Create(id: output.ItemId, quantity: output.Quantity);
                var name = isItem ? ItemDesc.Get(output.ItemId).Name : CargoDesc.Get(output.ItemId).Name;
                var done = State.completed;
                var status = done
                    ? StopPointerDownPropagation.Create(
                        content: SmallButton.Create(
                            action: Sappy.OnClaim,
                            icon: BasicIcons.Store))
                    : State.processing
                        ? MotionDiv.Create(
                            initial: new Initial
                            {
                                rotate = 0
                            },
                            animate: new Target
                            {
                                rotate = 360,
                                transition = new Transition
                                {
                                    rotate = new TransitionDetails(new Tween { duration = 5f, ease = Ease.Linear })
                                    {
                                        repeat = true
                                    }
                                }
                            },
                            children: Icon.Create(size: 2, symbol: BasicIcons.Cog))
                        : StopPointerDownPropagation.Create(
                            content: SmallButton.Create(
                                action: Sappy.RemoveFromQueue,
                                icon: BasicIcons.Cross));
                var progressBar = done || State.queued
                    ? Element.Null
                    : TimerBar.Create(
                        startTimeMs: State.startTimeMs,
                        duration: State.duration,
                        grow: true);

                return ProjectItem.Create(
                    entity: entity,
                    name: name,
                    extraInfo: P.Create(
                        text: State.status switch
                        {
                            PassiveCraftStatus.Queued => $"Est. {{0}}|~{TimeFormat.Short(State.queueTime)}",
                            PassiveCraftStatus.Processing => "Processing",
                            PassiveCraftStatus.Complete => "Completed"
                        }),
                    status: status,
                    progressBar: progressBar,
                    inProgress: !done,
                    action: Sappy.OnAction);
            }

            [SapTarget]
            private void OnAction() => Action(Props.entityId);

            [SapTarget]
            private void OnClaim() => RequestManager.Shared.PlayerPassiveCraftCollect(Props.entityId);
            [SapTarget]
            private void RemoveFromQueue() => RequestManager.Shared.PlayerPassiveCraftCancel(Props.entityId);


            private void OnPassiveCraftDelete(EventContext dbEvent, PassiveCraftState deletedValue)
            {
                if (State.queued && deletedValue.BuildingEntityId == Props.buildingEntityId && (deletedValue.Status == PassiveCraftStatus.Processing || (ulong)deletedValue.Timestamp.MicrosecondsSinceUnixEpoch < State.timestamp))
                {
                    UpdateQueueTime();
                }
            }

            private void OnPassiveCraftUpdate(EventContext dbEvent, PassiveCraftState oldValue, PassiveCraftState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(PassiveCraftState craft)
            {
                if (craft != null)
                {
                    SetRecipeId(craft.RecipeId);
                    SetStatus(craft.Status);
                    SetTimestamp((ulong)craft.Timestamp.MicrosecondsSinceUnixEpoch);
                    SetDuration(CraftingRecipeDesc.Get(craft.RecipeId).TimeRequirement);
                }
                else
                {
                    ResetState();
                }
            }

            private void UpdateQueueTime()
            {
                var queueTime = PassiveCraftState.GetQueueTime(Props.buildingEntityId);

                QueueTimer.Stop();

                SetQueueTime(queueTime);

                if (State.queueTime <= 0)
                {
                    return;
                }

                QueueTimer = DoMotion.Tween(GetQueueTime, SetQueueTime, 0, State.queueTime);
            }

            private float GetQueueTime() => State.queueTime;
        }


        [RishValueType]
        public struct PassiveCraftingProjectItemProps
        {
            public ulong entityId;
            public ulong buildingEntityId;

            public Action<ulong> action;
        }

        [RishValueType]
        public struct PassiveCraftingProjectItemState
        {
            public int recipeId;
            public PassiveCraftStatus status;
            public ulong timestamp;
            public float duration;

            public float queueTime;

            public bool completed => status == PassiveCraftStatus.Complete;
            public bool processing => status == PassiveCraftStatus.Processing;
            public bool queued => status == PassiveCraftStatus.Queued;

            public long startTimeMs => (long)timestamp / 1000;
        }
    }
}