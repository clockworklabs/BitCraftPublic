using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddTravelerTaskPanels()
            {
                var db = connection.Db;
                foreach (var task in db.TravelerTaskDesc.Iter())
                {
                    yield return null;
                    var requirement = task.LevelRequirement;
                    var skill = db.SkillDesc.Id.Find(requirement.SkillId);
                    Add("Traveler task", Stacks(task.RequiredItems), Outputs(task.RewardedItems),
                        restrictions: skill != null && requirement.MinLevel > 0 ? new[] { $"{{0}} level {{1}}|~{skill.Name}|~{requirement.MinLevel}" } : null,
                        order: 45);
                }
            }
        }
    }
}