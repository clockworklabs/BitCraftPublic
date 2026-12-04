using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class OrderUpdate : RishElement<OrderUpdateProps, OrderUpdateState>, IMountingListener, IPropsListener<OrderUpdateProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate += OnClaimDescriptionUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClaimState.OnUpdate -= OnClaimDescriptionUpdate;
            }
            void IPropsListener<OrderUpdateProps>.PropsDidChange(OrderUpdateProps? prev)
            {
                if (prev.HasValue && prev.Value.claimEntityId == Props.claimEntityId) return;

                SetupClaimName(ClaimState.Get(Props.claimEntityId));
            }
            void IPropsListener<OrderUpdateProps>.PropsWillChange() { }

            protected override Element Render()
            {
                string name, spriteAddress;
                int tier;
                switch (Props.itemType)
                {
                    case ItemType.Item when ItemDesc.TryGet(Props.itemId, out var item):
                        name = item.Name;
                        spriteAddress = item.GetSpriteAddress(Props.quantity);
                        tier = item.Tier;
                        break;
                    case ItemType.Cargo when CargoDesc.TryGet(Props.itemId, out var cargo):
                        name = cargo.Name;
                        spriteAddress = cargo.IconAssetName;
                        tier = cargo.Tier;
                        break;
                    default:
                        name = null;
                        spriteAddress = null;
                        tier = 0;
                        break;
                }

                return AbstractNotification.Create(
                    tagIcon: Props.tagIcon,
                    tagTitle: Props.tagTitle,
                    tagColor: AbstractNotification.TagColor.Sea,
                    index: Props.index,
                    total: Props.total,
                    content: HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            Image.Create(className: "queued-notification-sprite", spriteAddress: spriteAddress),
                            TierBadge.Create(tier: tier),
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    H6.Create(text: name),
                                    P.Create(text: Props.description, enableRichText: true)
                                }),
                            Image.Create(className: "queued-order-notification-separator", spriteAddress: "UI/notification-trade-divider"),
                            Icon.Create(size: 3, symbol: BasicIcons.Pin),
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    P.Create(text: Props.buildingName),
                                    P.Create(text: State.claimName)
                                })
                        }));
            }

            private void OnClaimDescriptionUpdate(EventContext ctx, ClaimState oldValue, ClaimState newValue)
            {
                if (newValue.EntityId != Props.claimEntityId) return;

                SetupClaimName(oldValue);
            }

            private void SetupClaimName(ClaimState state) => SetClaimName(state?.Name ?? "Distant Claim");
        }

        [RishValueType]
        public struct OrderUpdateProps
        {
            public int index;
            public int total;

            public RishString tagIcon;
            public RishString tagTitle;
            public int itemId;
            public ItemType itemType;
            public int quantity;
            public RishString description;
            public RishString buildingName;
            public ulong claimEntityId;
        }

        [RishValueType]
        public struct OrderUpdateState
        {
            public RishString claimName;
        }
    }
}