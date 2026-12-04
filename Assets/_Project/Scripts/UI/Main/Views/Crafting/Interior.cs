using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Interior : RishElement<CraftingInteriorProps, CraftingInteriorState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<float> QueueTimer { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert += OnPassiveCraftInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete += OnPassiveCraftDelete;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert -= OnPassiveCraftInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete -= OnPassiveCraftDelete;

                QueueTimer.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                UpdateQueueTime();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var selector = RecipeSelector.Create(
                    entityId: Props.entityId,
                    functionType: Props.functionType,
                    inventoryIndex: Props.inventoryIndex,
                    selectedRecipeId: State.selectedRecipeId,
                    onSelection: SappyState.SetSelectedRecipeId);
                var projects = Props.inventoryIndex < 0
                    ? ActiveProjects.Create(
                        entityId: Props.entityId,
                        functionType: Props.functionType,
                        onOverlay: SappyProps.OnOverlay)
                    : ProcessingProjects.Create(
                        entityId: Props.entityId,
                        functionType: Props.functionType,
                        queueTime: State.processingQueueTime,
                        onOverlay: SappyProps.OnOverlay);

                return HStack.Create(
                    className: "align-items-center",
                    gap: 3,
                    children: new Children
                    {
                        selector,
                        State.selectedRecipeId < 0
                            ? projects
                            : UnstartedDetails.Create(
                                entityId: Props.entityId,
                                functionType: Props.functionType,
                                inventoryIndex: Props.inventoryIndex,
                                recipeId: State.selectedRecipeId,
                                processingQueueTime: State.processingQueueTime,
                                backAction: Sappy.Deselect)
                    });
            }

            [SapTarget]
            private void Deselect() => SetSelectedRecipeId(-1);

            private void OnPassiveCraftInsert(EventContext dbEvent, PassiveCraftState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId) return;

                UpdateQueueTime();
            }

            private void OnPassiveCraftDelete(EventContext dbEvent, PassiveCraftState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId) return;

                UpdateQueueTime();
            }

            private void UpdateQueueTime()
            {
                //var queueTime = PassiveCraftState.GetQueueTime(Props.entityId);
                var queueTime = 0f;

                QueueTimer.Stop();

                SetProcessingQueueTime(queueTime);

                if (State.processingQueueTime <= 0)
                {
                    return;
                }

                QueueTimer = DoMotion.Tween(GetProcessingQueueTime, SetProcessingQueueTime, 0, State.processingQueueTime, Ease.Linear);
            }

            private float GetProcessingQueueTime() => State.processingQueueTime;
        }

        [RishValueType]
        public struct CraftingInteriorProps
        {
            public ulong entityId;
            public int functionType;
            public int inventoryIndex;

            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct CraftingInteriorState
        {
            public int selectedRecipeId;
            public float processingQueueTime;

            [Default]
            private static CraftingInteriorState Default => new()
            {
                selectedRecipeId = -1
            };
        }
    }
}