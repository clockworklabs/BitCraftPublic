using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private const string AchievementPanelTitle = "Achievement";

        private partial class InteractionPanel
        {
            [RequiresManagedContext]
            private Element RenderAchievementRewards(Interaction[] rows)
            {
                var achievements = new Children();
                foreach (var name in rows.Select(row => row.Label).Distinct().OrderBy(name => name))
                    achievements.Add(P.Create(className: "text-center", text: name));

                return EntityDetailPanel.Create(title: Props.title, children: achievements);
            }
        }

        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddAchievementPanels()
            {
                var db = connection.Db;
                foreach (var achievement in db.AchievementDesc.Iter())
                {
                    yield return null;
                    var requirements = achievement.ItemDisc.Select(Item).Concat(achievement.CargoDisc.Select(Cargo))
                        .Concat(achievement.ResourceDisc.Select(Resource));
                    Add(AchievementPanelTitle, outputs: achievement.CollectibleRewards.Select(Collectible), requirements: requirements,
                        label: achievement.Name, restrictions: AchievementRequirements(achievement.Requisites), order: 25);
                }
            }

            private IEnumerable<string> AchievementRequirements(IEnumerable<int> ids)
            {
                foreach (var id in ids)
                    if (connection.Db.AchievementDesc.Id.Find(id) is { } achievement)
                        yield return achievement.Name;
            }
        }
    }
}