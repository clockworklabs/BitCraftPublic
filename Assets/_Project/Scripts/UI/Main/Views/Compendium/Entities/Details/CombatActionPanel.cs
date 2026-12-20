using System.Collections.Generic;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddCombatActionPanels()
            {
                var db = connection.Db;
                var combatActions = db.CombatActionDesc.Iter().Where(action => action.LearnedByPlayer).ToArray();
                foreach (var weapon in db.WeaponDesc.Iter())
                {
                    yield return null;
                    foreach (var action in combatActions.Where(action => action.WeaponTypeRequirements.Contains(weapon.WeaponType)))
                    {
                        yield return null;
                        Add("Combat action", One(Item(weapon.ItemId)), label: action.Name,
                            restrictions: Restrictions(action.LevelRequirement == null ? null : new[] { action.LevelRequirement }), order: 30);
                    }
                }
            }
        }
    }
}