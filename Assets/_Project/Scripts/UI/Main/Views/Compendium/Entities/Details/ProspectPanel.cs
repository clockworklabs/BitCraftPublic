using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private const string ProspectPanelTitle = "Prospect";

        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddProspectPanels(IReadOnlyDictionary<int, EnemyAiParamsDesc> herds)
            {
                var db = connection.Db;
                var prospectingUnlocks = db.AbilityUnlockDesc.AbilityTypeEnum.Filter((int)AbilityTypeEnum.Prospecting).ToArray();
                foreach (var prospect in db.ProspectingDesc.Iter())
                {
                    yield return null;
                    var unlock = prospectingUnlocks.FirstOrDefault(entry => entry.AbilityData == null
                        || entry.AbilityData is AbilityType.Prospecting ability && ability.Prospecting_ == prospect.Id);
                    var skillRequirements = SkillAndToolRequirements(unlock?.LevelRequirements, null).ToArray();
                    var cost = Stacks(prospect.ConsumedItemsByAbilityTrigger);
                    var requirements = prospect.BiomeRequirements.Select(BiomeLink);
                    var output = herds.TryGetValue(prospect.EnemyAiDescId, out var herd)
                        ? One(Creature((int)herd.EnemyType))
                        : ClumpResources(prospect.ResourceClumpId);
                    Add(ProspectPanelTitle, cost, output, requirements, label: prospect.Name, order: 25,
                        recipeRequirements: skillRequirements.Concat(ProspectingTrailDetails(prospect)),
                        additionalOutputs: Outputs(prospect.StepItemStacks).Select(item => new AdditionalOutput("Step rewards", item)));
                }
            }

            private static IEnumerable<RecipeRequirement> ProspectingTrailDetails(ProspectingDesc prospect)
            {
                if (prospect.BreadCrumbCount is { Count: >= 2 } steps)
                {
                    // Include the final walk from the last breadcrumb to the resource.
                    var minSteps = steps[0] + 1;
                    var maxSteps = steps[1] + 1;
                    var stepCount = minSteps == maxSteps ? $"{minSteps}" : $"{{0}}–{{1}}|~{minSteps}|~{maxSteps}";
                    yield return new RecipeRequirement(minSteps == 1 && maxSteps == 1 ? "1 step" : $"{{0}} steps|~{stepCount}", BasicIcons.Move);
                }

                if (prospect.DistanceBetweenBreadCrumbs is { Count: >= 2 } distances)
                {
                    // Trail generation scales the sampled spacing by 3.333 before placing the next node.
                    const double distanceScale = 3.333;
                    var averageDistance = (distances[0] + (double)distances[1]) / 2 * distanceScale;
                    yield return new RecipeRequirement($"Average Distance: {{0}}|~{averageDistance:0}", BasicIcons.Direction);
                }
            }
        }
    }
}