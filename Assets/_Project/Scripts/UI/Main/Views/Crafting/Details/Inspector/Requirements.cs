using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class Details
        {
            public partial class Inspector
            {
                private partial class Requirements : RishElement<RequirementsProps>
                {
                    protected override Element Render()
                    {
                        if (!CraftingRecipeDesc.TryGet(Props.recipeId, out var recipe))
                        {
                            return Element.Null;
                        }

                        var sufficientBadge = SmallBadge.Sufficient;
                        var sufficientDeployableBadge = SmallBadge.Create(icon: BasicIcons.Check, color: SmallBadge.Color.Yellow);
                        var insufficientBadge = SmallBadge.Insufficient;
                        var difficultBadge = SmallBadge.Slow;

                        var children = new Children();

                        if (recipe.BuildingRequirement != null)
                        {
                            var requirement = recipe.BuildingRequirement;
                            var buildingType = BuildingTypeDesc.Get(requirement.BuildingType);
                            children.Add(Requirement.Create(key: 1, icon: BasicIcons.House, label: $"Lv. {{0}} {{1}}|~{requirement.Tier}|~{buildingType.Name}", value: sufficientBadge));
                        }

                        foreach (var requirement in Props.skillRequirements)
                        {
                            var skill = SkillDesc.Get(requirement.skillId);
                            var icon = requirement.yield == 0f ? insufficientBadge : (requirement.yield >= 1f ? sufficientBadge : difficultBadge);
                            children.Add(Requirement.Create(key: 2, icon: skill.IconAssetName, label: $"Lv. {{0}} {{1}}|~{requirement.level}|~{skill.Name}", value: icon));
                        }

                        foreach (var requirement in Props.toolRequirements)
                        {
                            var toolType = ToolTypeDesc.Get(requirement.toolType);
                            children.Add(Requirement.Create(key: 3, icon: BasicIcons.Tool, label: $"Lv. {{0}} {{1}}|~{requirement.tier}|~{toolType.Name}", value: requirement.sufficed ? sufficientBadge : insufficientBadge));
                        }

                        children.Add(SimpleTooltip.Create(
                             content: Requirement.Create(
                                 icon: Props.materialsFromDeployable ? SimplifiedIcons.Cart : BasicIcons.Material,
                                 label: "Materials Acquired",
                                 value: Props.materialsFromDeployable ? sufficientDeployableBadge : Props.materialsSufficed ? sufficientBadge : insufficientBadge),
                             text: "Some materials will be withdrawn from a nearby deployable",
                             showTip: true));

                        if (Props.playerLimit.HasValue)
                        {
                            children.Add(Requirement.Create(key: 4, icon: BasicIcons.Menu, label: $"Projects Limit: {{0}}/{{1}}|~{Props.playerCount}|~{Props.playerLimit}", value: Props.playerCount < Props.playerLimit ? sufficientBadge : insufficientBadge));
                        }

                        if (Props.availableSlots.HasValue)
                        {
                            children.Add(Requirement.Create(key: 5, icon: BasicIcons.Store, label: $"Available Slots: {{0}}|~{Props.availableSlots}", value: Props.availableSlots.Value > 0 ? sufficientBadge : insufficientBadge));
                        }

                        if (Props.extraRequirements.Count > 0)
                        {
                            for (int i = 0, n = Props.extraRequirements.Count; i < n; i++)
                            {
                                var requirement = Props.extraRequirements[i];
                                children.Add(Requirement.Create(key: (ulong)(6 + i), icon: requirement.icon, label: requirement.label, value: P.Create(text: requirement.stat)));
                            }
                        }
                        else
                        {
                            children.Add(Requirement.Create(key: 6, icon: BasicIcons.Damage, label: "Effort to craft", value: H6.Create(text: $"{recipe.ActionsRequired * Props.multiplier - Props.existingProgress}")));
                            var estimatedTime = recipe.IsPassive ? recipe.TimeRequirement : ProgressiveActionState.EstimatedTime(recipe, Props.multiplier, Props.existingProgress);
                            children.Add(Requirement.Create(key: 7, icon: BasicIcons.Timer, label: "Estimated time", value: H6.Create(text: TimeFormat.Medium(estimatedTime))));
                        }

                        return VStack.Create(gap: 2, children: children);
                    }
                }

                [RishValueType]
                public struct RequirementsProps
                {
                    public int recipeId;
                    public int existingProgress;
                    public int multiplier;
                    public RishList<SkillRequirement> skillRequirements;
                    public RishList<ToolRequirement> toolRequirements;
                    public RishList<ExtraRequirement> extraRequirements;
                    public bool materialsSufficed;
                    public bool materialsFromDeployable;
                    public int playerCount;
                    public int? playerLimit;
                    public int? availableSlots;
                }
            }
        }
    }
}