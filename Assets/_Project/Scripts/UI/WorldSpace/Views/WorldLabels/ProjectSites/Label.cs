using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ProjectSiteLabels
    {
        public partial class Label : RishElement<LabelProps, LabelState>, IMountingListener, IPropsListener<LabelProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate += Sappy.ProjectSiteState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate -= Sappy.ProjectSiteState_OnUpdate;
            }

            void IPropsListener<LabelProps>.PropsDidChange(LabelProps? prev)
            {
                if (prev.HasValue && prev.Value.entityId == Props.entityId) return;

                Setup(ProjectSiteState.Get(Props.entityId));
            }

            void IPropsListener<LabelProps>.PropsWillChange() { }

            protected override Element Render() => State.name.IsEmpty
                ? Element.Null
                : WorldLabel.Create(
                    entityId: Props.entityId,
                    show: Props.show,
                    content: new WorldLabelContent
                    {
                        title = State.name,
                        detail1 = $"{{0}} / {{1}}|~{State.progress}|~{State.actionsRequired}",
                        badge = new SmallBadgeProps
                        {
                            icon = SimplifiedIcons.Construction,
                            color = SmallBadge.Color.Yellow
                        },
                        icon = State.icon
                    },
                    yOffset: 3);

            [SapTarget(typeof(RemoteTableHandle<EventContext, ProjectSiteState>.UpdateEventHandler))]
            private void ProjectSiteState_OnUpdate(EventContext context, ProjectSiteState oldRow, ProjectSiteState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(ProjectSiteState state)
            {

                if (state == null || !ConstructionRecipeDesc.TryGet(state.ConstructionRecipeId, out var recipeDesc) || !BuildingDesc.TryGet(recipeDesc.BuildingDescriptionId, out var desc))
                {
                    SetName(default(RishString));
                    return;
                }

                SetName(desc.Name);
                var icon = string.Empty;
                foreach (var skill in SkillDesc.ProfessionSkills)
                {
                    if (desc.RelatesToSkill(skill.Id))
                    {
                        icon = skill.IconAssetName;
                        break;
                    }
                }
                SetIcon(icon);
                SetProgress(state.Progress);
                SetActionsRequired(recipeDesc.ActionsRequired);
            }
        }

        [RishValueType]
        public struct LabelProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct LabelState
        {
            public RishString name;
            public RishString icon;
            public int progress;
            public int actionsRequired;
        }
    }
}