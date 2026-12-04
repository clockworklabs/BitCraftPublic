using System;

namespace BitCraft.Spacetime
{
    public partial record AbilityType
    {
        public static implicit operator AbilityTypeEnum(AbilityType value)
        {
            return value.ToEnum();
        }


        private AbilityTypeEnum ToEnum()
        {
            return this switch
            {
                Unsupported => AbilityTypeEnum.Unsupported,
                AddToToolbelt => AbilityTypeEnum.AddToToolbelt,
                AutoAttack => AbilityTypeEnum.AutoAttack,
                CombatAction => AbilityTypeEnum.CombatAction,
                Custom => AbilityTypeEnum.Custom,
                DeployableDeploy => AbilityTypeEnum.DeployableDeploy,
                Eat => AbilityTypeEnum.Eat,
                PlaceablePlace => AbilityTypeEnum.PlaceablePlace,
                Equip => AbilityTypeEnum.Equip,
                Prospecting => AbilityTypeEnum.Prospecting,
                DeployableToggle => AbilityTypeEnum.DeployableToggle,
                EquipPreset => AbilityTypeEnum.EquipPreset,
                Emote => AbilityTypeEnum.Emote,
                _ => throw new NotImplementedException()
            };
        }
    }
}