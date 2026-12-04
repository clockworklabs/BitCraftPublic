using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class EquipmentDesc
    {
        public static IEnumerable<EquipmentDesc> Enumerator => SpacetimeService.conn.Db.EquipmentDesc.Iter();

        public int PrimaryKey => ItemId;

        public static EquipmentDesc Get(int index)
        {
            return SpacetimeService.conn.Db.EquipmentDesc.ItemId.Find(index);
        }

        public static bool TryGet(int id, out EquipmentDesc equipment)
        {
            equipment = Get(id);

            return equipment != null;
        }

        public static bool IsEquipment(int itemId)
        {
            return SpacetimeService.conn.Db.EquipmentDesc.ItemId.Find(itemId) != null;
        }

        public bool MeetsLevelRequirement()
        {
            if (LevelRequirement != null && Player.Local != null)
            {
                var playerSkillLevel = Player.Local.State.LevelInSkill(LevelRequirement.SkillId);
                return playerSkillLevel >= LevelRequirement.Level;
            }
            return true;
        }

        public float? GetStat(CharacterStatType stat) => Stats.FirstOrDefault(x => x.Id == stat)?.Value;
    }
}