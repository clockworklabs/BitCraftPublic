using System.Collections.Generic;
using System.Linq;
using BitCraft.UI.Randy;

namespace BitCraft.Spacetime
{
    public partial class BuffDesc
    {
        public static IEnumerable<BuffDesc> Enumerator => SpacetimeService.conn.Db.BuffDesc.Iter();

        public static BuffDesc Get(int id) => SpacetimeService.conn.Db.BuffDesc.Id.Find(id);

        public static bool TryGet(int id, out BuffDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static string GetDescription(PlayerState playerState, BuffDesc buff)
        {
            var buffType = SpacetimeService.conn.Db.BuffTypeDesc.Id.Find(buff.BuffTypeId);
            switch ((BuffCategory)buffType.Category)
            {
                case BuffCategory.FriendWarpDebuff:
                    {
                        return "Unable to warp to a friend for a while.";
                    }
                case BuffCategory.RezSicknessLongTerm:
                    {
                        return "Reduced health, speed and stamina.";
                    }
                case BuffCategory.RezSicknessShortTerm:
                    {
                        return "Dizzy from KO, reduced action speed.";
                    }
                case BuffCategory.Generic:
                case BuffCategory.Sprint:
                    return $"{CharacterStatDesc.StatsDetailsString(buff.Stats)}";
                case BuffCategory.InnerLight:
                    {
                        return "A magical light imbues you.\nYou feel safe from dangers.";
                    }
                case BuffCategory.Darkness:
                    return "Dangerous creatures lurk in the dark!\nStay near a fire to avoid being ambushed.";
                case BuffCategory.CarryCargo:
                    return "Carrying a heavy cargo, movement speed encumbered.";
                case BuffCategory.Starving:
                    return "Starving, taking damage.";
                case BuffCategory.NearbyFlame:
                    return "A nearby flame is keeping enemies away.";
            }

            // The rest require PlayerState.
            // This can happen upon losing connection shortly
            if (playerState == null)
            {
                return "";
            }

            switch ((BuffCategory)buffType.Category)
            {
                case BuffCategory.Freezing:
                    {
                        var debuffId = buff.Id;
                        var debuff = EnvironmentDebuffDesc.Get(debuffId);
                        var coldResistance = playerState.GetStatAsInt(CharacterStatType.ColdProtection);
                        var inWater = TerrainChunks.IsCellSubmerged(Player.Local.SmallHexTileCoordinates.ParentLargeTile);
                        return $"\"{{0}}\", need {{1}} {{2}} resistance, have {{3}}, taking {{4}} dmg/sec |~{(debuff.ResistanceUnmetText)}|~{debuff.ResistanceLevel}|~{debuff.ResistanceType}|~{coldResistance}|~{(inWater ? debuff.WaterDamage : debuff.GroundDamage)}";
                    }
                case BuffCategory.Overheating:
                    {
                        var debuffId = buff.Id;
                        var debuff = EnvironmentDebuffDesc.Get(debuffId);
                        var heatResistance = playerState.GetStatAsInt(CharacterStatType.HeatProtection);
                        var inWater = TerrainChunks.IsCellSubmerged(Player.Local.SmallHexTileCoordinates.ParentLargeTile);
                        return $"\"{{0}}\", need {{1}} {{2}} resistance, have {{3}}, taking {{4}} dmg/sec |~{(debuff.ResistanceUnmetText)}|~{debuff.ResistanceLevel}|~{debuff.ResistanceType}|~{heatResistance}|~{(inWater ? debuff.WaterDamage : debuff.GroundDamage)}";
                    }
            }

            return null;
        }

        public static string BuffDetailsString(List<int> buffs)
        {
            string str = "";

            // Make sure the stats keep the same order
            var buffList = buffs.ToList();
            buffList.Sort();
            foreach (var buff in buffList)
            {
                str = @$"{{0}}\n<style=h4yellow>{{1}}</style>
Lasts {{2}}
{{3}}|~{str}|~{Get(buff).Description}|~{TimeFormat.Long(Get(buff).Duration)}|~{CharacterStatDesc.StatsDetailsString(Get(buff).Stats)}";
            }
            return str;
        }
    }

    public partial class BuffTypeDesc
    {
        /*
        public static IEnumerable<BuffTypeDesc> FilterByCategory(BuffCategory type) //DAB Note: remove this when STDB fixes bug
        {
            return Query(a => a.Category == type);
        }
        */
    }

    public static class BuffCategoryExtensions
    {
        public static bool HasOnlyOneBuff(this BuffCategory category)
        {
            switch (category)
            {
                case BuffCategory.None:
                case BuffCategory.Generic:
                    return false;

                default:
                    return true;
            }
        }
    }
}