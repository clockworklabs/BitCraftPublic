using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ActiveProjects : RishElement<NewActiveProjectsProps, NewActiveProjectsState>, IMountingListener, IPropsListener
        {
            private Dictionary<ulong, CountdownId> Countdowns { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert += ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete += ProgressiveActionState_OnDelete;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += ProgressiveActionState_OnUpdate;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnInsert += PublicProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnDelete += PublicProgressiveActionState_OnDelete;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert -= ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete -= ProgressiveActionState_OnDelete;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= ProgressiveActionState_OnUpdate;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnInsert -= PublicProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.PublicProgressiveActionState.OnDelete -= PublicProgressiveActionState_OnDelete;

                RemoveAllCountdowns();
            }

            void IPropsListener.PropsDidChange()
            {
                SetupDescriptionId(BuildingState.Get(Props.entityId));
                SetupProjects(SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.entityId).ToArray());
                SetupPublicProjects();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (State.selectedEntityId > 0)
                {
                    return ActiveDetails.Create(
                        entityId: State.selectedEntityId,
                        buildingEntityId: Props.entityId,
                        backAction: Sappy.Deselect);
                }

                if (!BuildingDesc.TryGet(State.descriptionId, out var description) || !description.HasFunctionType(Props.functionType, out var function))
                {
                    return Element.Null;
                }

                var playerLimit = function.ConcurrentCraftsPerPlayer;
                var maxCraftingCount = function.CraftingSlots;

                var completedProjects = new Children();
                foreach (var id in State.completedProjects)
                {
                    completedProjects.Add(ActiveItem.Create(
                        key: id,
                        entityId: id,
                        buildingEntityId: Props.entityId,
                        status: ProgressiveActionStatus.Completed,
                        action: SappyState.SetSelectedEntityId));
                }
                var craftingProjects = new Children();
                foreach (var id in State.craftingProjects)
                {
                    craftingProjects.Add(ActiveItem.Create(
                        key: id,
                        entityId: id,
                        buildingEntityId: Props.entityId,
                        status: ProgressiveActionStatus.Active,
                        action: SappyState.SetSelectedEntityId));
                }
                var inactiveProjects = new Children();
                foreach (var id in State.inactiveProjects)
                {
                    inactiveProjects.Add(ActiveItem.Create(
                        key: id,
                        entityId: id,
                        buildingEntityId: Props.entityId,
                        status: ProgressiveActionStatus.Suspended,
                        action: SappyState.SetSelectedEntityId));
                }
                var publicProjects = new Children();
                foreach (var id in State.publicProjects)
                {
                    publicProjects.Add(ActiveItem.Create(
                        key: id,
                        entityId: id,
                        buildingEntityId: Props.entityId,
                        status: ProgressiveActionStatus.None,
                        action: SappyState.SetSelectedEntityId));
                }

                var completedProjectsCount = completedProjects.Count;
                var craftingProjectsCount = craftingProjects.Count;
                var inactiveProjectsCount = inactiveProjects.Count;
                var publicProjectsCount = publicProjects.Count;
                var playerCount = completedProjectsCount + craftingProjectsCount + inactiveProjectsCount;

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        ActiveHeading.Create(
                            entityId: Props.entityId,
                            playerCount: playerCount,
                            playerLimit: playerLimit,
                            craftingCount: State.craftingCount,
                            maxCraftingCount: maxCraftingCount),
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
                                    number: craftingProjectsCount,
                                    icon: BasicIcons.ArrowUp,
                                    title: "Crafting",
                                    otherNumber: State.craftingCount - craftingProjectsCount,
                                    children: craftingProjects),
                                Group.Create(
                                    key: 3,
                                    number: inactiveProjectsCount,
                                    icon: BasicIcons.ArrowUp,
                                    title: "Inactive",
                                    actionLabel: inactiveProjectsCount > 0 ? "Remove All Inactive" : null,
                                    action: Sappy.StartRemoveInactive,
                                    isActionSecondary: true,
                                    children: inactiveProjects),
                                Group.Create(
                                    key: 4,
                                    number: publicProjectsCount,
                                    icon: BasicIcons.ArrowUp,
                                    title: "Help others",
                                    action: Sappy.StartRemoveInactive,
                                    isActionSecondary: true,
                                    children: publicProjects)
                            })
                    });
            }

            [SapTarget]
            private void ClaimAll() => RequestManager.Shared.CollectCraftAll(Props.entityId);

            [SapTarget]
            private void StartRemoveInactive()
            {
                using (ManagedContext.New())
                {
                    OnOverlay(ActiveRemoveOverlay.Create(
                        inactiveProjects: State.inactiveProjects,
                        backAction: Sappy.CloseOverlay));
                }
            }

            [SapTarget]
            private void Deselect() => SetSelectedEntityId(0);

            private void SetupDescriptionId(BuildingState state) => SetDescriptionId(state?.BuildingDescriptionId ?? 0);

            private void SetupProjects(ProgressiveActionState[] states)
            {
                SetInactiveProjects(RishList<ulong>.Null);
                SetCraftingProjects(RishList<ulong>.Null);
                SetCompletedProjects(RishList<ulong>.Null);

                if (states != null)
                {
                    foreach (var state in states)
                    {
                        if (state.OwnerEntityId != Player.LocalEntityId) continue;

                        switch (state.GetStatus())
                        {
                            case ProgressiveActionStatus.Active:
                                AddCraftingProject(state);
                                break;
                            case ProgressiveActionStatus.Suspended:
                                AddInactiveProject(state.EntityId);
                                break;
                            case ProgressiveActionStatus.Completed:
                                AddCompletedProject(state.EntityId);
                                break;
                        }
                    }

                    SetCraftingCount(states.Count(s => s.GetStatus() == ProgressiveActionStatus.Active));
                }
                else
                {
                    SetCraftingCount(0);
                }
            }

            private void SetupPublicProjects()
            {
                using (ManagedContext.New())
                {
                    var publicProjects = new RishList<ulong>();

                    foreach (var publicProgressiveAction in SpacetimeService.conn.Db.PublicProgressiveActionState
                                 .BuildingEntityId.Filter(Props.entityId))
                    {
                        if (publicProgressiveAction.OwnerEntityId != Player.LocalEntityId &&
                            ProgressiveActionState.TryGet(publicProgressiveAction.EntityId,
                                out var progressiveActionState) &&
                            progressiveActionState.GetStatus() != ProgressiveActionStatus.Completed)
                        {
                            publicProjects.Add(publicProgressiveAction.EntityId);
                        }
                    }

                    SetPublicProjects(publicProjects);
                }
            }

            private void ProgressiveActionState_OnInsert(EventContext dbEvent, ProgressiveActionState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId) return;

                SetCraftingCount(State.craftingCount + 1);

                if (insertedValue.OwnerEntityId != Player.LocalEntityId) return;

                AddCraftingProject(insertedValue);
            }

            private void ProgressiveActionState_OnDelete(EventContext dbEvent, ProgressiveActionState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId) return;

                var status = deletedValue.GetStatus();

                if (status == ProgressiveActionStatus.Active)
                {
                    SetCraftingCount(State.craftingCount - 1);
                }

                if (deletedValue.OwnerEntityId != Player.LocalEntityId)
                {
                    RemovePublicProject(deletedValue.EntityId);
                    return;
                }

                switch (status)
                {
                    case ProgressiveActionStatus.Suspended:
                        RemoveInactiveProject(deletedValue.EntityId);
                        break;
                    case ProgressiveActionStatus.Active:
                        RemoveCraftingProject(deletedValue.EntityId);
                        break;
                    case ProgressiveActionStatus.Completed:
                        RemoveCompletedProject(deletedValue.EntityId);
                        break;
                }
            }

            private void ProgressiveActionState_OnUpdate(EventContext dbEvent, ProgressiveActionState oldValue, ProgressiveActionState newValue)
            {
                if (newValue.BuildingEntityId != Props.entityId) return;

                var oldStatus = oldValue.GetStatus();
                var newStatus = newValue.GetStatus();

                // Refresh expiration timer
                AddCountdown(newValue.EntityId, newValue.GetSecondsUntilInactive());

                if (oldStatus == newStatus) return;

                if (oldStatus == ProgressiveActionStatus.Active)
                {
                    SetCraftingCount(State.craftingCount - 1);
                }

                if (newValue.OwnerEntityId != Player.LocalEntityId)
                {
                    if (newStatus == ProgressiveActionStatus.Completed)
                    {
                        RemovePublicProject(newValue.EntityId);
                    }
                    return;
                }

                switch (newStatus)
                {
                    case ProgressiveActionStatus.Suspended:
                        RemoveCraftingProject(newValue.EntityId);
                        AddInactiveProject(newValue.EntityId);
                        break;
                    case ProgressiveActionStatus.Active:
                        RemoveInactiveProject(newValue.EntityId);
                        AddCraftingProject(newValue);
                        break;
                    case ProgressiveActionStatus.Completed:
                        RemoveCraftingProject(newValue.EntityId);
                        AddCompletedProject(newValue.EntityId);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private void PublicProgressiveActionState_OnInsert(EventContext context, PublicProgressiveActionState row)
            {
                if (row.BuildingEntityId != Props.entityId || row.OwnerEntityId == Player.LocalEntityId) return;

                AddPublicProject(row.EntityId);
            }
            private void PublicProgressiveActionState_OnDelete(EventContext context, PublicProgressiveActionState row)
            {
                if (row.BuildingEntityId != Props.entityId || row.OwnerEntityId == Player.LocalEntityId) return;

                RemovePublicProject(row.EntityId);
            }

            private void AddInactiveProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    SetInactiveProjects(new RishList<ulong> { State.inactiveProjects, entityId });
                }
            }
            private void RemoveInactiveProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var projects = new RishList<ulong>();
                    foreach (var id in State.inactiveProjects)
                    {
                        if (id == entityId) continue;
                        projects.Add(id);
                    }

                    SetInactiveProjects(projects);
                }
            }

            private void AddPublicProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    SetPublicProjects(new RishList<ulong> { State.publicProjects, entityId });
                }
            }
            private void RemovePublicProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var projects = new RishList<ulong>();
                    foreach (var id in State.publicProjects)
                    {
                        if (id == entityId) continue;
                        projects.Add(id);
                    }

                    SetPublicProjects(projects);
                }
            }

            private void AddCraftingProject(ProgressiveActionState state)
            {
                using (ManagedContext.New())
                {
                    SetCraftingProjects(new RishList<ulong> { State.craftingProjects, state.EntityId });
                }

                AddCountdown(state.EntityId, state.GetSecondsUntilInactive());
            }

            private void RemoveCraftingProject(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    var projects = new RishList<ulong>();
                    foreach (var id in State.craftingProjects)
                    {
                        if (id == entityId) continue;
                        projects.Add(id);
                    }

                    SetCraftingProjects(projects);
                }

                RemoveCountdown(entityId);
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

            private void AddCountdown(ulong entityId, float seconds)
            {
                if (Countdowns.TryGetValue(entityId, out var current))
                {
                    current.Stop();
                }

                Countdowns[entityId] = DoMotion.Countdown(seconds, OnInactive);
            }

            private void RemoveCountdown(ulong entityId)
            {
                if (!Countdowns.TryGetValue(entityId, out var current))
                {
                    return;
                }

                current.Stop();
                Countdowns.Remove(entityId);
            }

            private void RemoveAllCountdowns()
            {
                foreach (var countdown in Countdowns.Values)
                {
                    countdown.Stop();
                }
                Countdowns.Clear();
            }


            private void OnInactive()
            {
                for (var i = State.craftingProjects.Count - 1; i >= 0; i--)
                {
                    var entityId = State.craftingProjects[i];
                    // This check should no longer needed since the countdowns are now properly stopped before clearing the dictionary
                    if (!ProgressiveActionState.TryGet(entityId, out var state) || !state.IsInactive())
                    {
                        continue;
                    }
                    RemoveCraftingProject(entityId);
                    AddInactiveProject(entityId);
                }
            }

            [SapTarget]
            private void CloseOverlay() => OnOverlay(Element.Null);
        }

        [RishValueType]
        public struct NewActiveProjectsProps
        {
            public ulong entityId;
            public int functionType;

            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct NewActiveProjectsState
        {
            public int descriptionId;

            public ulong selectedEntityId;

            public RishList<ulong> completedProjects;
            public RishList<ulong> craftingProjects;
            public RishList<ulong> inactiveProjects;
            public RishList<ulong> publicProjects;

            public int craftingCount;
        }
    }
}