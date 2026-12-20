using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private sealed partial class InteractionIndex
        {
            private IEnumerable<object> AddAbilityPanels()
            {
                var db = connection.Db;
                var unlocks = db.AbilityUnlockDesc.Iter().ToArray();
                foreach (var ability in db.AbilityCustomDesc.Iter())
                {
                    yield return null;
                    var unlock = unlocks.FirstOrDefault(entry =>
                        entry.AbilityData is AbilityType.Custom custom && custom.Custom_ == ability.Id);
                    var restrictions = Restrictions(unlock?.LevelRequirements, knowledge: unlock?.RequiredKnowledges)
                        .Concat(ClaimTechRequirements(Positive(unlock?.RequiredClaimTechId ?? 0)));
                    var inputs = Inputs(ability.InputItemStacks);
                    Add("Use ability", inputs, Rolled(ability.OutputItemStacks), restrictions: restrictions, label: ability.AbilityName,
                        additionalOutputs: PlaceableSpawns(ability.SpawnedPlaceables));
                }

                foreach (var unlock in unlocks)
                {
                    yield return null;
                    var entity = unlock.AbilityData switch
                    {
                        AbilityType.AddToToolbelt tool => Item(tool.AddToToolbelt_),
                        AbilityType.Equip equipment => Item(equipment.Equip_),
                        AbilityType.Eat food => Item(food.Eat_),
                        AbilityType.PlaceablePlace place => Item(place.PlaceablePlace_),
                        _ => default
                    };
                    if (!entity.IsValid) continue;
                    var restrictions = Restrictions(unlock.LevelRequirements, knowledge: unlock.RequiredKnowledges)
                        .Concat(ClaimTechRequirements(Positive(unlock.RequiredClaimTechId))).ToArray();
                    if (restrictions.Length > 0) Add("Unlock action", One(entity), restrictions: restrictions, order: 35);
                }
            }
        }
    }
}