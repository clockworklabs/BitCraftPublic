using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProcessingProjects : RishElement<CraftingPassiveProjectsProps, CraftingPassiveProjectsState>, IMountingListener, IPropsListener<CraftingPassiveProjectsProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert += OnPassiveCraftInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete += OnPassiveCraftDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate += OnPassiveCraftUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert -= OnPassiveCraftInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete -= OnPassiveCraftDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate -= OnPassiveCraftUpdate;
            }

            void IPropsListener<CraftingPassiveProjectsProps>.PropsDidChange(CraftingPassiveProjectsProps? prev)
            {
                if (prev.HasValue)
                {
                    var prevValue = prev.Value;
                    if (prevValue.entityId == Props.entityId && prevValue.functionType == Props.functionType)
                    {
                        return;
                    }
                }

                SetupDescriptionId(BuildingState.Get(Props.entityId));
                SetupProjects();
            }

            void IPropsListener<CraftingPassiveProjectsProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (State.selectedEntityId > 0)
                {
                    return ProcessingDetails.Create(
                        entityId: State.selectedEntityId,
                        buildingEntityId: Props.entityId,
                        backAction: Sappy.Deselect);
                }

                if (!BuildingDesc.TryGet(State.descriptionId, out var description) || !description.HasFunctionType(Props.functionType, out var function))
                {
                    return Element.Null;
                }

                var playerLimit = function.ConcurrentCraftsPerPlayer;
                var maxProcessingCount = function.RefiningSlots + function.RefiningCargoSlots;

                var completedProjects = new Children();
                foreach (var id in State.completedProjects)
                {
                    completedProjects.Add(ProcessingItem.Create(
                        key: id,
                        entityId: id,
                        buildingEntityId: Props.entityId,
                        action: SappyState.SetSelectedEntityId));
                }
                var processingProjects = new Children();
                foreach (var id in State.processingProjects)
                {
                    processingProjects.Add(ProcessingItem.Create(
                        key: id,
                        entityId: id,
                        buildingEntityId: Props.entityId,
                        action: SappyState.SetSelectedEntityId));
                }
                var queuedProjects = new Children();
                foreach (var id in State.queuedProjects)
                {
                    queuedProjects.Add(ProcessingItem.Create(
                        key: id,
                        entityId: id,
                        buildingEntityId: Props.entityId,
                        action: SappyState.SetSelectedEntityId));
                }

                var completedProjectsCount = completedProjects.Count;
                var processingProjectsCount = processingProjects.Count;
                var queuedProjectsCount = queuedProjects.Count;
                var playerCount = completedProjectsCount + processingProjectsCount + queuedProjectsCount;

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        ProcessingHeading.Create(
                            entityId: Props.entityId,
                            playerCount: playerCount,
                            playerLimit: playerLimit,
                            processingCount: State.processingCount,
                            maxProcessingCount: maxProcessingCount,
                            queueTime: Props.queueTime),
                        Image.Create(
                            className: new ClassName
                            {
                                "crafting-divider",
                                "themed",
                                "tint-gold--50",
                                "dm-tint-cloud--50"
                            },
                            spriteAddress: "UI/active-crafting-projects-divider"),
                        VScrollView.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            children: new Children
                            {
                                Group.Create(
                                    key: 1,
                                    number: completedProjectsCount,
                                    icon: BasicIcons.Check,
                                    title: "Completed",
                                    actionLabel: completedProjectsCount > 0 ? "Collect" : null,
                                    action: Sappy.ClaimAll,
                                    children: completedProjects),
                                Group.Create(
                                    key: 2,
                                    number: processingProjectsCount,
                                    icon: BasicIcons.ArrowUp,
                                    title: "Processing",
                                    otherNumber: State.processingCount - processingProjectsCount,
                                    children: processingProjects),
                                Group.Create(
                                    key: 3,
                                    number: queuedProjectsCount,
                                    icon: BasicIcons.ArrowUp,
                                    title: "Queued",
                                    otherNumber: State.processingCount - maxProcessingCount - queuedProjectsCount,
                                    actionLabel: queuedProjectsCount > 0 ? "Clear Queue" : null,
                                    action: Sappy.StartClearQueue,
                                    isActionSecondary: true,
                                    children: queuedProjects)
                            })
                    });
            }

            [SapTarget]
            private void ClaimAll() => RequestManager.Shared.PlayerPassiveCraftCollectAll(Props.entityId);

            [SapTarget]
            private void StartClearQueue()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(ProcessingClearQueueOverlay.Create(
                        clearAction: Sappy.ClearQueue,
                        backAction: Sappy.CloseOverlay));
                }
            }
            
            [SapTarget]
            private void ClearQueue()
            {
                foreach (var entityId in State.queuedProjects)
                {
                    RequestManager.Shared.PlayerPassiveCraftCancel(entityId);
                }
            }

            [SapTarget]
            private void Deselect() => SetSelectedEntityId(0);

            private void SetupDescriptionId(BuildingState state) => SetDescriptionId(state?.BuildingDescriptionId ?? 0);

            private void SetupProjects()
            {
                using (ManagedContext.New())
                {
                    var queuedProjects = new RishList<ulong>();
                    var processingProjects = new RishList<ulong>();
                    var completedProjects = new RishList<ulong>();
                    var processingCount = 0;
                    foreach (var state in SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(Props.entityId))
                    {
                        if (state.Status == PassiveCraftStatus.Processing) processingCount++;
                        if (state.OwnerEntityId != Player.LocalEntityId) continue;
                        switch (state.Status)
                        {
                            case PassiveCraftStatus.Queued:
                                queuedProjects.Add(state.EntityId);
                                break;
                            case PassiveCraftStatus.Processing:
                                processingProjects.Add(state.EntityId);
                                break;
                            case PassiveCraftStatus.Complete:
                                completedProjects.Add(state.EntityId);
                                break;
                            default:
                                throw new ArgumentOutOfRangeException();
                        }
                    }

                    SetQueuedProjects(queuedProjects);
                    SetProcessingProjects(processingProjects);
                    SetCompletedProjects(completedProjects);
                    SetProcessingCount(processingCount);
                }
            }

            private void OnPassiveCraftInsert(EventContext dbEvent, PassiveCraftState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId) return;

                if (insertedValue.Status == PassiveCraftStatus.Processing)
                {
                    SetProcessingCount(State.processingCount + 1);
                }

                if (insertedValue.OwnerEntityId != Player.LocalEntityId) return;

                switch (insertedValue.Status)
                {
                    case PassiveCraftStatus.Queued:
                        AddQueuedProject(insertedValue.EntityId);
                        break;
                    case PassiveCraftStatus.Processing:
                        AddProcessingProject(insertedValue.EntityId);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private void OnPassiveCraftDelete(EventContext dbEvent, PassiveCraftState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId) return;

                if (deletedValue.Status == PassiveCraftStatus.Processing)
                {
                    SetProcessingCount(State.processingCount - 1);
                }

                if (deletedValue.OwnerEntityId != Player.LocalEntityId) return;

                switch (deletedValue.Status)
                {
                    case PassiveCraftStatus.Queued:
                        RemoveQueuedProject(deletedValue.EntityId);
                        break;
                    case PassiveCraftStatus.Processing:
                        RemoveProcessingProject(deletedValue.EntityId);
                        break;
                    case PassiveCraftStatus.Complete:
                        RemoveCompletedProject(deletedValue.EntityId);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private void OnPassiveCraftUpdate(EventContext dbEvent, PassiveCraftState oldValue, PassiveCraftState newValue)
            {
                if (newValue.BuildingEntityId != Props.entityId || oldValue.Status == newValue.Status)
                {
                    return;
                }

                if (newValue.Status == PassiveCraftStatus.Complete)
                {
                    SetProcessingCount(State.processingCount - 1);
                }

                if (newValue.OwnerEntityId != Player.LocalEntityId) return;

                switch (newValue.Status)
                {
                    case PassiveCraftStatus.Processing:
                        RemoveQueuedProject(newValue.EntityId);
                        AddProcessingProject(newValue.EntityId);
                        break;
                    case PassiveCraftStatus.Complete:
                        RemoveProcessingProject(newValue.EntityId);
                        AddCompletedProject(newValue.EntityId);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private void AddQueuedProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    SetQueuedProjects(new RishList<ulong> { State.queuedProjects, entityId });
                }
            }
            private void RemoveQueuedProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var projects = new RishList<ulong>();
                    foreach (var id in State.queuedProjects)
                    {
                        if (id == entityId) continue;
                        projects.Add(id);
                    }

                    SetQueuedProjects(projects);
                }
            }

            private void AddProcessingProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    SetProcessingProjects(new RishList<ulong> { State.processingProjects, entityId });
                }
            }
            private void RemoveProcessingProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var projects = new RishList<ulong>();
                    foreach (var id in State.processingProjects)
                    {
                        if (id == entityId) continue;
                        projects.Add(id);
                    }

                    SetProcessingProjects(projects);
                }
            }

            private void AddCompletedProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    SetCompletedProjects(new RishList<ulong> { State.completedProjects, entityId });
                }
            }
            private void RemoveCompletedProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var projects = new RishList<ulong>();
                    foreach (var id in State.completedProjects)
                    {
                        if (id == entityId) continue;
                        projects.Add(id);
                    }

                    SetCompletedProjects(projects);
                }
            }

            [SapTarget]
            private void CloseOverlay() => OnOverlay(Element.Null);
        }

        [RishValueType]
        public struct CraftingPassiveProjectsProps
        {
            public ulong entityId;
            public int functionType;
            public float queueTime;

            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct CraftingPassiveProjectsState
        {
            public int descriptionId;

            public ulong selectedEntityId;

            public RishList<ulong> completedProjects;
            public RishList<ulong> processingProjects;
            public RishList<ulong> queuedProjects;

            public int processingCount;
        }
    }
}