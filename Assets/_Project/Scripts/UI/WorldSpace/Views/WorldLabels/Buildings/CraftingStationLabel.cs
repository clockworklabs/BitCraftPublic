using System.Collections.Generic;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class BuildingLabels
    {
        public partial class CraftingStationLabel : RishElement<CraftingStationLabelProps, CraftingStationLabelState>, IMountingListener, IPropsListener<CraftingStationLabelProps>
        {
            private List<ulong> ActiveProgressiveActions { get; } = new();
            private CountdownId InactiveCheckCountdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert += Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate += Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert += Sappy.ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate += Sappy.ProgressiveActionState_OnUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnBeforeDelete += Sappy.ProgressiveActionState_OnBeforeDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert += Sappy.PassiveCraftState_OnInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate += Sappy.PassiveCraftState_OnUpdate;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete += Sappy.PassiveCraftState_OnDelete;

                CheckForInactiveActions();
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuildingNicknameState.OnInsert -= Sappy.BuildingNicknameState_OnInsert;
                SpacetimeService.conn.Db.BuildingNicknameState.OnUpdate -= Sappy.BuildingNicknameState_OnUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert -= Sappy.ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnUpdate -= Sappy.ProgressiveActionState_OnUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnBeforeDelete -= Sappy.ProgressiveActionState_OnBeforeDelete;
                SpacetimeService.conn.Db.PassiveCraftState.OnInsert -= Sappy.PassiveCraftState_OnInsert;
                SpacetimeService.conn.Db.PassiveCraftState.OnUpdate -= Sappy.PassiveCraftState_OnUpdate;
                SpacetimeService.conn.Db.PassiveCraftState.OnDelete -= Sappy.PassiveCraftState_OnDelete;
                
                ActiveProgressiveActions.Clear();
                InactiveCheckCountdown.Stop();
            }

            void IPropsListener<CraftingStationLabelProps>.PropsDidChange(CraftingStationLabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                SetupStaticData();
                Setup(BuildingNicknameState.Get(Props.entityId));

                foreach (var state in SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.entityId))
                {
                    if (state.RecipeId <= 0)
                    {
                        continue;
                    }

                    if (state.OwnerEntityId != Player.LocalEntityId)
                    {
                        if (!Props.showCraftsRequiringHelp || SpacetimeService.conn.Db.PublicProgressiveActionState.EntityId.Find(state.EntityId) == null)
                        {
                            continue;
                        }
                    }

                    var status = state.GetStatus();
                    if (state.OwnerEntityId == Player.LocalEntityId)
                    {
                        switch (status)
                        {
                            case ProgressiveActionStatus.Completed:
                                IncreaseCompletedCount();
                                break;
                            case ProgressiveActionStatus.Active:
                                ActiveProgressiveActions.Add(state.EntityId);
                                IncreaseProcessingCount();
                                break;
                            case ProgressiveActionStatus.Suspended:
                                IncreaseInactiveCount();
                                break;
                        }
                    }
                    else
                    {
                        if (status != ProgressiveActionStatus.Completed)
                        {
                            IncreaseRequestingHelpCount();
                        }
                    }
                }

                foreach (var state in SpacetimeService.conn.Db.PassiveCraftState.BuildingEntityId.Filter(Props.entityId))
                {
                    if (state.RecipeId <= 0 || state.OwnerEntityId != Player.LocalEntityId) continue;

                    switch (state.Status)
                    {
                        case PassiveCraftStatus.Complete:
                            IncreaseCompletedCount();
                            break;
                        case PassiveCraftStatus.Processing:
                            IncreaseProcessingCount();
                            break;
                    }
                }
            }
            void IPropsListener<CraftingStationLabelProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (Props.onlyShowLabelsForPersonalCrafts && State.completedCount == 0 && State.inactiveCount == 0 && State.processingCount == 0)
                {
                    return Element.Null;
                }

                return State.title.IsEmpty
                    ? Element.Null
                    : WorldLabel.Create(
                        entityId: Props.entityId,
                        show: Props.show,
                        content: new WorldLabelContent
                        {
                            title = State.title,
                            detail1 = State.completedCount > 0 ? $"{{0}} Complete|~{State.completedCount}" : null,
                            detail2 = State.inactiveCount > 0
                                ? $"{{0}} Inactive|~{State.inactiveCount}"
                                : State.processingCount > 0
                                    ? $"{{0}} Crafting|~{State.processingCount}"
                                    : State.requestingHelpCount > 0
                                        ? $"{{0}} Requesting Help|~{State.requestingHelpCount}"
                                        : null,
                            icon = State.icon,
                            greenDetail1 = State.completedCount > 0
                        });
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.RowEventHandler))]
            private void BuildingNicknameState_OnInsert(EventContext context, BuildingNicknameState row)
            {
                if (row.EntityId != Props.entityId) return;

                Setup(row);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingNicknameState>.UpdateEventHandler))]
            private void BuildingNicknameState_OnUpdate(EventContext context, BuildingNicknameState oldRow, BuildingNicknameState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ProgressiveActionState>.RowEventHandler))]
            private void ProgressiveActionState_OnInsert(EventContext context, ProgressiveActionState row)
            {
                if (row.BuildingEntityId != Props.entityId || row.RecipeId <= 0 || row.OwnerEntityId != Player.LocalEntityId) return;
                if (row.BuildingEntityId != Props.entityId || row.RecipeId <= 0) return;

                if (row.OwnerEntityId != Player.LocalEntityId)
                {
                    if (!Props.showCraftsRequiringHelp || SpacetimeService.conn.Db.PublicProgressiveActionState.EntityId.Find(row.EntityId) == null)
                    {
                        return;
                    }
                }

                var status = row.GetStatus();
                if (row.OwnerEntityId == Player.LocalEntityId)
                {
                    switch (status)
                    {
                        case ProgressiveActionStatus.Completed:
                            IncreaseCompletedCount();
                            break;
                        case ProgressiveActionStatus.Active:
                            ActiveProgressiveActions.Add(row.EntityId);
                            IncreaseProcessingCount();
                            break;
                        case ProgressiveActionStatus.Suspended:
                            IncreaseInactiveCount();
                            break;
                    }
                }
                else
                {
                    if (status != ProgressiveActionStatus.Completed)
                    {
                        IncreaseRequestingHelpCount();
                    }
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ProgressiveActionState>.UpdateEventHandler))]
            private void ProgressiveActionState_OnUpdate(EventContext context, ProgressiveActionState oldRow, ProgressiveActionState newRow)
            {
                if (newRow.BuildingEntityId != Props.entityId || newRow.OwnerEntityId != Player.LocalEntityId) return;
                if (newRow.BuildingEntityId != Props.entityId) return;

                if (newRow.OwnerEntityId != Player.LocalEntityId)
                {
                    if (!Props.showCraftsRequiringHelp || SpacetimeService.conn.Db.PublicProgressiveActionState.EntityId.Find(newRow.EntityId) == null)
                    {
                        return;
                    }
                }

                var newStatus = newRow.GetStatus();
                var oldStatus = oldRow.GetStatus();

                if (newStatus == oldStatus) return;

                if (newRow.OwnerEntityId == Player.LocalEntityId)
                {
                    switch (newStatus)
                    {
                        case ProgressiveActionStatus.Completed:
                            IncreaseCompletedCount();
                            break;
                        case ProgressiveActionStatus.Active:
                            ActiveProgressiveActions.Add(newRow.EntityId);
                            IncreaseProcessingCount();
                            break;
                        case ProgressiveActionStatus.Suspended:
                            IncreaseInactiveCount();
                            break;
                    }

                    switch (oldStatus)
                    {
                        case ProgressiveActionStatus.Completed:
                            DecreaseCompletedCount();
                            break;
                        case ProgressiveActionStatus.Active:
                            ActiveProgressiveActions.Remove(newRow.EntityId);
                            DecreaseProcessingCount();
                            break;
                        case ProgressiveActionStatus.Suspended:
                            DecreaseInactiveCount();
                            break;
                    }
                }
                else
                {
                    if (newStatus == ProgressiveActionStatus.Completed)
                    {
                        DecreaseRequestingHelpCount();
                    }
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ProgressiveActionState>.RowEventHandler))]
            private void ProgressiveActionState_OnBeforeDelete(EventContext context, ProgressiveActionState row)
            {
                if (row.BuildingEntityId != Props.entityId || row.RecipeId <= 0 || row.OwnerEntityId != Player.LocalEntityId) return;

                if (row.OwnerEntityId != Player.LocalEntityId)
                {
                    if (!Props.showCraftsRequiringHelp || SpacetimeService.conn.Db.PublicProgressiveActionState.EntityId.Find(row.EntityId) == null)
                    {
                        return;
                    }
                }

                var status = row.GetStatus();
                if (row.OwnerEntityId == Player.LocalEntityId)
                {
                    switch (status)
                    {
                        case ProgressiveActionStatus.Completed:
                            DecreaseCompletedCount();
                            break;
                        case ProgressiveActionStatus.Active:
                            ActiveProgressiveActions.Remove(row.EntityId);
                            DecreaseProcessingCount();
                            break;
                        case ProgressiveActionStatus.Suspended:
                            DecreaseInactiveCount();
                            break;
                    }
                }
                else
                {
                    if (status != ProgressiveActionStatus.Completed)
                    {
                        // Only decrease count if it wasn't already decreased on completion
                        DecreaseRequestingHelpCount();
                    }
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PassiveCraftState>.RowEventHandler))]
            private void PassiveCraftState_OnInsert(EventContext context, PassiveCraftState row)
            {
                if (row.BuildingEntityId != Props.entityId || row.RecipeId <= 0 || row.OwnerEntityId != Player.LocalEntityId) return;

                switch (row.Status)
                {
                    case PassiveCraftStatus.Complete:
                        IncreaseCompletedCount();
                        break;
                    case PassiveCraftStatus.Processing:
                        IncreaseProcessingCount();
                        break;
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PassiveCraftState>.UpdateEventHandler))]
            private void PassiveCraftState_OnUpdate(EventContext context, PassiveCraftState oldRow, PassiveCraftState newRow)
            {
                if (newRow.BuildingEntityId != Props.entityId || newRow.OwnerEntityId != Player.LocalEntityId || newRow.Status == oldRow.Status) return;

                var newCompleted = newRow.RecipeId > 0 && newRow.Status == PassiveCraftStatus.Complete;
                var newProcessing = newRow.RecipeId > 0 && newRow.Status == PassiveCraftStatus.Processing;
                if (newCompleted)
                {
                    IncreaseCompletedCount();
                }
                else if (newProcessing)
                {
                    IncreaseProcessingCount();
                }

                var oldCompleted = oldRow.RecipeId > 0 && oldRow.Status == PassiveCraftStatus.Complete;
                var oldProcessing = oldRow.RecipeId > 0 && oldRow.Status == PassiveCraftStatus.Processing;
                if (oldCompleted)
                {
                    DecreaseCompletedCount();
                }
                else if (oldProcessing)
                {
                    DecreaseProcessingCount();
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, PassiveCraftState>.RowEventHandler))]
            private void PassiveCraftState_OnDelete(EventContext context, PassiveCraftState row)
            {
                if (row.BuildingEntityId != Props.entityId || row.RecipeId <= 0 || row.OwnerEntityId != Player.LocalEntityId) return;

                switch (row.Status)
                {
                    case PassiveCraftStatus.Complete:
                        DecreaseCompletedCount();
                        break;
                    case PassiveCraftStatus.Processing:
                        DecreaseProcessingCount();
                        break;
                }
            }

            private void SetupStaticData()
            {
                string name;
                string icon = null;
                if (BuildingState.TryGet(Props.entityId, out var state) &&
                    BuildingDesc.TryGet(state.BuildingDescriptionId, out var desc))
                {
                    name = desc.Name;
                    foreach (var skill in SkillDesc.ProfessionSkills)
                    {
                        if (desc.RelatesToSkill(skill.Id))
                        {
                            icon = skill.IconAssetName;
                            break;
                        }
                    }
                }
                else
                {
                    name = null;
                }

                SetName(name);
                SetIcon(icon);
            }
            private void Setup(BuildingNicknameState state) => SetNickname(state?.Nickname);

            private void IncreaseCompletedCount() => SetCompletedCount(State.completedCount + 1);
            private void DecreaseCompletedCount() => SetCompletedCount(State.completedCount - 1);

            private void IncreaseProcessingCount() => SetProcessingCount(State.processingCount + 1);
            private void DecreaseProcessingCount() => SetProcessingCount(State.processingCount - 1);

            private void IncreaseInactiveCount() => SetInactiveCount(State.inactiveCount + 1);
            private void DecreaseInactiveCount() => SetInactiveCount(State.inactiveCount - 1);

            private void IncreaseRequestingHelpCount() => SetRequestingHelpCount(State.requestingHelpCount + 1);
            private void DecreaseRequestingHelpCount() => SetRequestingHelpCount(State.requestingHelpCount - 1);
            [SapTarget]
            private void CheckForInactiveActions()
            {
                for (var i = ActiveProgressiveActions.Count - 1; i >= 0; i--)
                {
                    if (!ProgressiveActionState.TryGet(ActiveProgressiveActions[i], out var progressiveAction) || progressiveAction.GetStatus() is ProgressiveActionStatus.Suspended)
                    {
                        ActiveProgressiveActions.RemoveAtSwapBack(i);
                        DecreaseProcessingCount();
                        IncreaseInactiveCount();
                    }
                }

                InactiveCheckCountdown.Stop();
                InactiveCheckCountdown = DoMotion.Countdown(1, Sappy.CheckForInactiveActions);
            }
        }

        [RishValueType]
        public struct CraftingStationLabelProps
        {
            public ulong entityId;
            public bool show;
            public bool onlyShowLabelsForPersonalCrafts;
            public bool showCraftsRequiringHelp;
        }

        [RishValueType]
        public struct CraftingStationLabelState
        {
            public RishString name;
            public RishString nickname;
            public RishString icon;

            public int completedCount;
            public int inactiveCount;
            public int processingCount;
            public int requestingHelpCount;

            public RishString title => nickname.IsEmpty ? name : nickname;
        }
    }
}