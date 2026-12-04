using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ConstructionModal
    {
        private partial class Content : RishElement<ContentProps, ContentState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate += OnPlayerActionUpdate;
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate += OnProjectSiteUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
                SpacetimeService.conn.Db.EquipmentState.OnUpdate += OnEquipmentUpdated;
                SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.PlayerActionState.OnUpdate -= OnPlayerActionUpdate;
                SpacetimeService.conn.Db.ProjectSiteState.OnUpdate -= OnProjectSiteUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
                SpacetimeService.conn.Db.EquipmentState.OnUpdate -= OnEquipmentUpdated;
                SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                if (ProjectSiteState.TryGet(Props.entityId, out var projectSite))
                {
                    UpdateDecayWarning(projectSite);
                    SetProgress(projectSite.Progress, projectSite.CurrentActionLimit());
                }

                SetupRequirements();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var heading = VStack.Create(
                    gap: 2,
                    className: "align-items-center",
                    children: new Children
                    {
                        Image.Create(
                            spriteAddress: Props.iconAddress,
                            className: "construction-icon"),
                        H5.Create(text: TierFormat.LongName(Props.tier)),
                        H3.Create(text: Props.name)
                    });

                var description = P.Create(text: Props.description);

                var warning = State.hideDecayMessage
                    ? Element.Null
                    : H6.Create(className: "text-red", text: "This structure is not on a claim and will slowly decay");

                var workDisabled = !State.toolRequirementFulfilled || State.progress >= State.actionsLimit || State.yield == 0f;

                var requirements = ConstructionRequirements.Create(entityId: Props.entityId, items: Props.requirements.items, cargos: Props.requirements.cargos, toolType: Props.requirements.toolType, toolTier: Props.requirements.toolTier, toolFulfilled: State.toolRequirementFulfilled, skillId: Props.requirements.skillId, skillLevel: Props.requirements.skillLevel, yield: State.yield);

                var progressBar = ConstructionProgressBar.Create(progress: State.progress, actionsRequired: Props.requirements.actionsRequired, actionsLimit: State.actionsLimit, showTooltips: workDisabled && State.workButtonHovered);

                var workButton = State.buildInProgress ?
                    ConstructionWorkButton.Create(disabled: false, buildInProgress: true, action: StopWork, onHovered: SetWorkButtonHovered) :
                    ConstructionWorkButton.Create(disabled: workDisabled, buildInProgress: false, action: DoWork, onHovered: SetWorkButtonHovered);

                return VStack.Create(
                    className: "text-center",
                    gap: 3,
                    children: new Children
                    {
                        heading,
                        description,
                        warning,
                        requirements,
                        progressBar,
                        workButton
                    });
            }

            private void DoWork() => RequestManager.Shared.AdvanceProject(Props.entityId);

            private void StopWork() => RequestManager.Shared.PlayerCancel();

            private void OnPlayerActionUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    if (newValue.LastActionResult == PlayerActionResult.Cancel || newValue.Target != Props.entityId)
                    {
                        SetBuildInProgress(false);
                    }
                    else if (oldValue.ActionType != newValue.ActionType)
                    {
                        SetBuildInProgress(newValue.ActionType == PlayerActionType.Build);
                    }
                }
            }

            private void OnProjectSiteUpdate(EventContext dbEvent, ProjectSiteState oldValue, ProjectSiteState newValue)
            {
                if (newValue.EntityId != Props.entityId)
                {
                    return;
                }

                UpdateDecayWarning(newValue);
                SetProgress(newValue.Progress, newValue.CurrentActionLimit());
            }

            private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId == Player.LocalEntityId)
                {
                    SetupRequirements();
                }
            }

            private void OnEquipmentUpdated(EventContext dbEvent, EquipmentState oldValue, EquipmentState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    SetupRequirements();
                }
            }

            private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
            {
                SetupRequirements();
            }

            private void UpdateDecayWarning(ProjectSiteState projectSite)
            {
                var buildingId = ConstructionRecipeDesc.Get(projectSite.ConstructionRecipeId)?.BuildingDescriptionId ?? 0;
                var building = BuildingDesc.Get(buildingId);
                var hideDecayMessage = projectSite.OwnerId > 0 ||
                    (building?.HasCategory(BuildingCategory.ClaimTotem) ?? false) ||
                    projectSite.ResourcePlacementRecipeId != 0;

                SetHideDecayMessage(hideDecayMessage);
            }

            private void SetProgress(int progress, int actionsLimit)
            {
                SetProgress(progress);
                SetActionsLimit(actionsLimit);
            }

            private void SetupRequirements()
            {
                SetToolRequirementFulfilled(Player.Local.State.HasToolLevel(ToolTypeDesc.Get(Props.requirements.toolType), Props.requirements.toolTier));
                SetYield(Props.requirements.skillId != 0 ? YieldCalculator.GetYield(new LevelRequirement { Level = Props.requirements.skillLevel, SkillId = Props.requirements.skillId }, Player.Local.Experience.ExperienceStacks) : 1f);
            }

        }

        public struct Material
        {
            public int id;
            public int quantity;
        }

        [RishValueType]
        public struct Requirements
        {
            public int actionsRequired;
            public RishList<Material> items;
            public RishList<Material> cargos;
            public int toolType;
            public int toolTier;
            public int skillId;
            public int skillLevel;
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong entityId;
            public RishString iconAddress;
            public RishString name;
            public int tier;
            public RishString description;
            public Requirements requirements;
        }

        [RishValueType]
        public struct ContentState
        {
            public RishList<ConstructionMaterial> materials;
            public bool hideDecayMessage;
            public bool workButtonHovered;
            public bool buildInProgress;
            public int progress;
            public int actionsLimit;
            public bool toolRequirementFulfilled;
            public float yield;
        }
    }
}