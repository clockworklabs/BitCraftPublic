using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class EquipPresetAction : RishElement<EquipPresetActionProps>
        {
            protected override Element Render()
            {
                var content = Content.Create(
                    visualState: Props.visualState,
                    actionIcon: BasicIcons.Equip,
                    spriteAddress: "UI/character-equipment-silhouette-fill",
                    blockRaycast: Props.interactable,
                    active: Props.active,
                    count: Props.count + 1,
                    cooldown: Props.cooldown,
                    globalCooldown: Props.globalCooldown);

                return content;
            }
        }

        [RishValueType]
        public struct EquipPresetActionProps
        {
            public VisualState visualState;
            public int id;
            public bool interactable;
            public bool active;
            public int? count;
            public float cooldown;
            public float globalCooldown;
        }
    }
}