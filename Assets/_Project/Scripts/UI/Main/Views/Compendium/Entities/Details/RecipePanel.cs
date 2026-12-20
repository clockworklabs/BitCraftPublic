using System.Linq;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class InteractionPanel
        {
            [RequiresManagedContext]
            private Element RenderRecipe(Interaction row, Element selector)
            {
                var requirements = new Children();
                foreach (var requirement in row.RecipeRequirements)
                    requirements.Add(string.IsNullOrEmpty(requirement.Icon) ? P.Create(text: requirement.Label)
                        : BadgeLabel.Create(badge: requirement.Icon, label: requirement.Label));

                var linkedRequirements = row.CraftingRecipe == null && row.Requirements.Length > 0
                    ? Grid.Create(gap: 1, alignment: Grid.Alignment.Center,
                        children: CreateLinks(row.Requirements, EntityDetailTab.Use, row.Id))
                    : Element.Null;

                var inputs = CreateLinks(row.Inputs, EntityDetailTab.Use, row.Id);
                var outputEntities = row.CraftingRecipe != null ? CraftingOutputs(row) : row.Outputs;
                var outputs = CreateLinks(outputEntities, row.OutputTab, row.Id);
                if (row.TerrainOutput is { } terrain)
                {
                    outputs.Add(terrain.Type == TerrainOutputType.Paving
                        ? PavingConcept.Create(id: terrain.Id)
                        : PillarShapingConcept.Create(id: terrain.Id, playerBasedTooltip: false));
                }

                var additionalSections = AdditionalOutputSections(row);

                var label = selector.IsValid ? null : row.DisplayLabel;
                return EntityDetailPanel.Create(
                    title: Props.title,
                    children: new Children
                    {
                        selector,
                        string.IsNullOrWhiteSpace(label) ? Element.Null : P.Create(className: "text-center", text: label),
                        RecipeSection("Requirements", requirements, wrap: false, extraContent: linkedRequirements),
                        RecipeSection(row.InputHeading ?? "Materials required", inputs),
                        requirements.Count + inputs.Count > 0 && outputs.Count + additionalSections.Count > 0
                            ? HStack.Create(className: "justify-content-center",
                                children: Icon.Create(size: 3, symbol: BasicIcons.ArrowDown))
                            : Element.Null,
                        string.IsNullOrWhiteSpace(row.Note) ? Element.Null : P.Create(className: "text-center", text: row.Note),
                        RecipeSection(row.OutputHeading ?? "Outputs", outputs),
                        additionalSections
                    });
            }

            [RequiresManagedContext]
            private static Element RecipeSection(RishString title, Children content, bool wrap = true,
                Element extraContent = default) => content.Count == 0 && !extraContent.IsValid
                ? Element.Null
                : VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        H6.Create(className: "text-center", text: title),
                        content.Count == 0 ? Element.Null : wrap
                            ? Grid.Create(gap: 1, alignment: Grid.Alignment.Center, children: content)
                            : VStack.Create(
                                className: new ClassName { "align-self-center", "align-items-start" },
                                gap: 2,
                                children: content),
                        extraContent
                    });
        }
    }
}