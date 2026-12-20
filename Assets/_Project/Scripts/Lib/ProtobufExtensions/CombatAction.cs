using BitCraft.Combat;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.UI.Randy;
using JetBrains.Annotations;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class CombatActionDesc
    {
        public static IEnumerable<CombatActionDesc> Enumerator => SpacetimeService.conn.Db.CombatActionDesc.Iter();

        public int PrimaryKey => Id;
        public bool IsRangedAttack => ProjectileSpeed > 0;

        public static CombatActionDesc Get(int id) => SpacetimeService.conn.Db.CombatActionDesc.Id.Find(id);

        public static bool TryGet(int id, out CombatActionDesc value)
        {
            value = Get(id);
            return value != null;
        }

        public static string GetWeaponsList(CombatActionDesc attack)
        {
            string weaponsList = "";
            bool first = true;
            foreach (var weaponType in attack.WeaponTypeRequirements)
            {
                if (weaponType != 0)
                {
                    if (first)
                    {
                        first = false;
                        weaponsList = WeaponTypeDesc.Get(weaponType).Name;
                    }
                    else
                    {
                        weaponsList = $"{{0}}, {{1}}|~{weaponsList}|~{WeaponTypeDesc.Get(weaponType).Name}";
                    }
                }
            }
            return weaponsList;
        }

        /*
        public static string GetDetails(int id, Player player = null) => GetDetails(Get(id), player);

        public static string GetDetails(CombatActionDesc attack, Player player = null)
        {
            if (attack == null)
            {
                return null;
            }

            var weapon = WeaponDesc.Null;
            if (player != null)
            {
                weapon = WeaponDesc.Get(player.State.MainHandItemId);
            }

            string str = $"<style=p><style=h3><b>{attack.Name}</b></style>\n{attack.Description}\n\nUsable with: {GetWeaponsList(attack)}\n\n";
            if (weapon != null && weapon.ItemId > 0 && !WeaponUtil.MeetRequirements(Player.Local.State, attack, out _))
            {
                str = $"{str}\n<style=red>Not usable with current weapon</style>\n";
            }
            else
            {
                if (weapon != null && weapon.ItemId > 0)
                {
                    str = $"{str}Deal {weapon.MinDamage * weapon.MaxDamage} Damage\n";
                    if (attack.StrengthMultiplier > 0)
                    {
                        str = $"{str}Attack Strength: {attack.StrengthMultiplier}\n";
                    }
                    str = $"{str}Cooldown {TimeFormat.Long(attack.Cooldown * weapon.Cooldown)}\n{attack.StaminaUse * weapon.StaminaUseMultiplier} Stamina\n";
                }
                else
                {
                    str = $"{str}Base Stamina: {attack.StaminaUse}\n";
                }
                str = $"{str}{attack.Range} Range\n</style>";
            }


            return str;
        }
        */

        public int GetBonusDamage(float weaponCooldown, bool isHuntingWeapon) => GetBonusDamage(StrengthMultiplier, weaponCooldown, isHuntingWeapon);

        public static int GetBonusDamage(float strengthMultiplier, float weaponCooldown, bool isHuntingWeapon)
        {
            const int strengthPerDamage = 15; // +1 damage per 15 strength

            var strength = CharacterStatsState.Stat(Player.LocalEntityId, isHuntingWeapon ? CharacterStatType.HuntingWeaponPower : CharacterStatType.Strength);
            var cooldown = 1f / weaponCooldown;
            var normalizedStrength = strength * strengthMultiplier / cooldown;

            return Mathf.CeilToInt(normalizedStrength / strengthPerDamage);
        }

        private static CombatActionDesc _huntingActionDesc;
        public static CombatActionDesc HuntingActionDesc => _huntingActionDesc ??= Enumerator.FirstOrDefault(desc => desc.AutoCast && (WeaponTypeDesc.Get(desc.WeaponTypeRequirements.FirstOrDefault())?.Hunting ?? false));
    }
}