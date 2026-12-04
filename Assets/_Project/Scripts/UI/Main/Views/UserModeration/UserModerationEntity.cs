#if !BITCRAFT_PRODUCTION
using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class UserModerationModal
    {
        public partial class UserModerationEntity : RishElement<UserModerationEntityProps>
        {
            protected override Element Render() => Props.type switch
            {
                EntityType.Item => ItemInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    selectable: true,
                    selected: Props.selected,
                    action: OnAction),
                EntityType.Cargo => CargoInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    selectable: true,
                    selected: Props.selected,
                    action: OnAction),
                EntityType.Collectible => CollectibleInstance.Create(
                    id: Props.id,
                    quantity: Props.quantity,
                    selectable: true,
                    selected: Props.selected,
                    action: OnAction)
            };

            private void OnAction() => Props.action?.Invoke(Props.id);
        }

        [RishValueType]
        public struct UserModerationEntityProps
        {
            public EntityType type;
            public int id;
            public int quantity;
            public bool selected;

            [IgnoreComparison]
            public Action<int> action;
        }
    }
}
#endif