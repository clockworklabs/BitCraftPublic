using System.Collections.Generic;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddEquipmentPanels()
            {
                var db = connection.Db;
                foreach (var equipment in db.EquipmentDesc.Iter())
                {
                    yield return null;
                    Add("Equip", One(Item(equipment.ItemId)),
                        restrictions: Restrictions(equipment.LevelRequirement == null ? null : new[] { equipment.LevelRequirement },
                            knowledge: equipment.RequiredKnowledges).Concat(AchievementRequirements(equipment.RequiredAchievements)), order: 30);
                }
            }
        }
    }
}