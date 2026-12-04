using BitCraft.Spacetime;
using System;

namespace BitCraft.UI.Randy
{
    // Unfortunately, Spacetime's AbilityType is a reference type record. We're using this in UI instead.
    public struct AbilityDesc
    {
        public AbilityTypeEnum type;
        public int targetId;

        public AbilityType ToAbilityType() => type switch
        {
            AbilityTypeEnum.AddToToolbelt => new AbilityType.AddToToolbelt(targetId),
            AbilityTypeEnum.AutoAttack => new AbilityType.AutoAttack(new SpacetimeDB.Unit()),
            AbilityTypeEnum.CombatAction => new AbilityType.CombatAction(targetId),
            AbilityTypeEnum.Custom => new AbilityType.Custom(targetId),
            AbilityTypeEnum.DeployableDeploy => new AbilityType.DeployableDeploy(targetId),
            AbilityTypeEnum.Eat => new AbilityType.Eat(targetId),
            AbilityTypeEnum.PlaceablePlace => new AbilityType.PlaceablePlace(targetId),
            AbilityTypeEnum.Equip => new AbilityType.Equip(targetId),
            AbilityTypeEnum.Prospecting => new AbilityType.Prospecting(targetId),
            AbilityTypeEnum.DeployableToggle => new AbilityType.DeployableToggle(targetId),
            AbilityTypeEnum.EquipPreset => new AbilityType.EquipPreset(targetId),
            AbilityTypeEnum.Emote => new AbilityType.Emote(targetId),
        };

        public Global.AbilityType ToGlobalAbilityType() => type switch
        {
            // there is no global ability at the moment, and it's unlikely there will be
            _ => throw new Exception("Is this really a global ability?"),
        };

        public static AbilityDesc From(AbilityType abilityType)
        {
            if (abilityType == null) return default;

            return abilityType switch
            {
                AbilityType.AddToToolbelt a => new AbilityDesc { type = AbilityTypeEnum.AddToToolbelt, targetId = a.AddToToolbelt_ },
                AbilityType.AutoAttack => new AbilityDesc { type = AbilityTypeEnum.AutoAttack },
                AbilityType.CombatAction combatAction => new AbilityDesc { type = AbilityTypeEnum.CombatAction, targetId = combatAction.CombatAction_ },
                AbilityType.Custom a => new AbilityDesc { type = AbilityTypeEnum.Custom, targetId = a.Custom_ },
                AbilityType.DeployableDeploy a => new AbilityDesc { type = AbilityTypeEnum.DeployableDeploy, targetId = a.DeployableDeploy_ },
                AbilityType.Eat eat => new AbilityDesc { type = AbilityTypeEnum.Eat, targetId = eat.Eat_ },
                AbilityType.PlaceablePlace place => new AbilityDesc { type = AbilityTypeEnum.PlaceablePlace, targetId = place.PlaceablePlace_ },
                AbilityType.Equip a => new AbilityDesc { type = AbilityTypeEnum.Equip, targetId = a.Equip_ },
                AbilityType.Prospecting a => new AbilityDesc { type = AbilityTypeEnum.Prospecting, targetId = a.Prospecting_ },
                AbilityType.DeployableToggle a => new AbilityDesc { type = AbilityTypeEnum.DeployableToggle, targetId = a.DeployableToggle_ },
                AbilityType.EquipPreset a => new AbilityDesc { type = AbilityTypeEnum.EquipPreset, targetId = a.EquipPreset_ },
                AbilityType.Emote a => new AbilityDesc { type = AbilityTypeEnum.Emote, targetId = a.Emote_ },
                _ => default
            };
        }

        public static AbilityDesc From(Global.AbilityType abilityType)
        {
            Log.Error("Is this really a global ability?");
            return default;
        }

        public static implicit operator AbilityDesc(AbilityType abilityType) => From(abilityType);
        public static implicit operator AbilityDesc(Global.AbilityType abilityType) => From(abilityType);
        public static implicit operator AbilityType(AbilityDesc desc) => desc.ToAbilityType();
        public static implicit operator Global.AbilityType(AbilityDesc desc) => desc.ToGlobalAbilityType();
    }
}