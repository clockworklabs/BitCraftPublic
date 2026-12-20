using System.Collections.Generic;
using BitCraft.Spacetime;
using System.Linq;

public static class WeaponUtil
{
    public static WeaponDesc GetWeapon(PlayerState playerState)
    {
        var weaponItem = playerState.Toolbelt.GetPocketContents(InventoryState.WeaponPocketIndex);
        if (weaponItem != null)
        {
            return WeaponDesc.Get(weaponItem.ItemId);
        }
        return null;
    }

    public static WeaponDesc GetHuntingWeapon(PlayerState playerState)
    {
        const int huntingSkillId = (int)SkillType.Hunting;
        var toolTypeDesc = SpacetimeService.conn.Db.ToolTypeDesc.SkillId.Find(huntingSkillId);

        var weaponItem = playerState.Toolbelt.GetPocketContents(toolTypeDesc.Id - 1);
        if (weaponItem != null)
        {
            return WeaponDesc.Get(weaponItem.ItemId);
        }
        return null;
    }

    public static WeaponDesc GetWeaponForEnemy(PlayerState playerState, EnemyState enemy)
    {
        if (enemy != null && enemy.Description.Huntable)
        {
            return GetHuntingWeapon(playerState);
        }
        return GetWeapon(playerState);
    }


    public static bool MeetRequirements(PlayerState playerState, CombatActionDesc action, out string errorMessage)
    {
        errorMessage = "";

        var weapon = GetWeapon(playerState);
        var huntingWeapon = GetHuntingWeapon(playerState);

        WeaponDesc matchingWeapon = null;

        if (action.WeaponTypeRequirements == null || action.WeaponTypeRequirements.Count == 0)
        {
            return true;
        }

        foreach (var req in action.WeaponTypeRequirements)
        {
            if (req == weapon?.WeaponType)
            {
                matchingWeapon = weapon;
                break;
            }
            if (req == huntingWeapon?.WeaponType)
            {
                matchingWeapon = huntingWeapon;
                break;
            }
        }

        errorMessage = "Weapon requirements not met";

        if (matchingWeapon == null)
        {
            // This can only happen if weapon breaks as an outcome of the last attack.
            // Error will be handled by the player's durability tracker.
            errorMessage = ""; //  "You do not have the required weapon to perform this action";
            return false;
        }

        if (!IAttackableEntity.TryGet(TargetManager.TargetEntityId, out var attackable))
        {
            errorMessage = ""; // Entity no longer exists. No need to print a message.
            return false;
        }

        //verify weapon desc exists
        if (!WeaponDesc.TryGet(matchingWeapon.ItemId, out _))
        {
            errorMessage = "Weapon not found";
            return false;
        }

        //verify tier
        var enemyTier = attackable.Tier;
        if (enemyTier > WeaponDesc.Get(matchingWeapon.ItemId).Tier)
        {
            errorMessage = $"Requires a Tier {{0}} weapon to perform this action|~{enemyTier}";
            return false;
        }

        return true;
    }
}