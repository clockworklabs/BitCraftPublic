using BitCraft.Spacetime;
using System;

public partial class AbilityBase
{
    public static AbilityBase FromServerType(AbilityType abilityType)
    {
        if (abilityType == null) return null;

        return abilityType switch
        {
            AbilityType.AddToToolbelt a => new AbilityAddToToolbelt(a.AddToToolbelt_),
            AbilityType.AutoAttack => new AbilityStageAttack(),
            AbilityType.CombatAction a => new AbilityCombatAction(a.CombatAction_),
            AbilityType.Custom a => new AbilityCustom(a.Custom_),
            AbilityType.DeployableDeploy a => new AbilityDeployableToggle(a.DeployableDeploy_), // old instances will be using Toggle as well
            AbilityType.Eat a => new AbilityEat(a.Eat_),
            AbilityType.PlaceablePlace a => new AbilityPlaceablePlace(a.PlaceablePlace_),
            AbilityType.Equip a => new AbilityEquip(a.Equip_),
            AbilityType.Prospecting a => new AbilityProspect(a.Prospecting_),
            AbilityType.DeployableToggle a => new AbilityDeployableToggle(a.DeployableToggle_),
            AbilityType.EquipPreset a => new AbilityEquipPreset(a.EquipPreset_),
            AbilityType.Emote a => new AbilityEmote(a.Emote_),

            AbilityType.Unsupported => throw new Exception("Use of Unsupported AbilityType"),
            _ => throw new Exception($"Unknown AbilityType {abilityType}")
        };
    }

    public static AbilityBase FromEnumType(AbilityTypeEnum abilityType, int id = 0, bool arg = false)
    {
        return abilityType switch
        {
            AbilityTypeEnum.AddToToolbelt => new AbilityAddToToolbelt(id),
            AbilityTypeEnum.AutoAttack => new AbilityStageAttack(),
            AbilityTypeEnum.CombatAction => new AbilityCombatAction(id, arg),
            AbilityTypeEnum.Custom => new AbilityCustom(id),
            AbilityTypeEnum.DeployableDeploy => new AbilityDeployableDeploy(id),
            AbilityTypeEnum.Eat => new AbilityEat(id),
            AbilityTypeEnum.PlaceablePlace => new AbilityPlaceablePlace(id),
            AbilityTypeEnum.Equip => new AbilityEquip(id),
            AbilityTypeEnum.Prospecting => new AbilityProspect(id),
            AbilityTypeEnum.DeployableToggle => new AbilityDeployableToggle(id),
            AbilityTypeEnum.EquipPreset => new AbilityEquipPreset(id),
            AbilityTypeEnum.Emote => new AbilityEmote(id),

            AbilityTypeEnum.Unsupported => throw new Exception("Use of Unsupported AbilityTypeEnum"),
            _ => throw new Exception($"Unknown AbilityTypeEnum {abilityType}")
        };
    }

}