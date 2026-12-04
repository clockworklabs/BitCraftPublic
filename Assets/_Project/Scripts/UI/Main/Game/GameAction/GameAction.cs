using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class GameAction : RishElement<GameActionProps>
    {
        public enum VisualState { Normal, Hovered, Pressed, Disabled, Display }
        public enum ErrorType { None, NotEnoughStamina }

        protected override Element Render() => Props.desc.type switch
        {
            AbilityTypeEnum.AddToToolbelt => AddToToolbeltAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.Eat => EatAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.CombatAction => CombatAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                ongoing: Props.ongoing,
                error: Props.error,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.AutoAttack => AutoAttackAction.Create(
                visualState: Props.visualState,
                interactable: Props.interactable,
                active: Props.active,
                error: Props.error,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.Prospecting => ProspectAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.Equip => EquipAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.DeployableDeploy => DeployableToggleAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.DeployableToggle => DeployableToggleAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.EquipPreset => EquipPresetAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.desc.targetId,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.Emote => EmoteAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.Custom => CustomAction.Create(
                visualState: Props.visualState,
                id: Props.desc.targetId,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown,
                globalCooldown: Props.globalCooldown),
            AbilityTypeEnum.PlaceablePlace => DefaultAction.Create(
                visualState: Props.visualState,
                abilityType: Props.desc.type,
                id: Props.desc.targetId,
                spriteAddress: ItemDesc.Get(Props.desc.targetId)?.IconAssetName,
                interactable: Props.interactable,
                active: Props.active,
                count: Props.count,
                cooldown: Props.cooldown),
            _ => Content.Create(
                blockRaycast: Props.interactable)
        };
    }

    [RishValueType]
    public struct GameActionProps
    {
        public GameAction.VisualState visualState;
        public AbilityDesc desc;
        public bool interactable;
        public bool active;
        public bool ongoing;
        public int? count;
        public GameAction.ErrorType error;
        public float cooldown;
        public float globalCooldown;
    }
}