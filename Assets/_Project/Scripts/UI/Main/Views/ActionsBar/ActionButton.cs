using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionBar
    {
        public partial class ActionButton : RishElement<ActionButtonProps, ActionButtonState>
        {
            protected override Element Render() => Props.desc.type switch
            {
                AbilityTypeEnum.AddToToolbelt => AddToToolbeltActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.Eat => EatActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.CombatAction => CombatActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.AutoAttack => AutoAttackActionButton.Create(cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.Prospecting => ProspectActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.Equip => EquipActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.DeployableDeploy => DeployableToggleActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.DeployableToggle => DeployableToggleActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.EquipPreset => EquipActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.Emote => EmoteActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                AbilityTypeEnum.Custom => CustomActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
                _ => AbilityActionButton.Create(desc: Props.desc, cooldown: Props.cooldown, action: SappyProps.Action),
            };
        }

        [RishValueType]
        public struct ActionButtonProps
        {
            public AbilityDesc desc;
            public float cooldown;
            public Action action;
        }

        [RishValueType]
        public struct ActionButtonState
        {
            public bool isDisabled;
        }
    }
}