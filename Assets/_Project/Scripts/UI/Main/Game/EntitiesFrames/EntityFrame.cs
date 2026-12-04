using System;
using RishUI;
using RishUI.Events;
using Sappy;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    [Flags]
    public enum EntityBadges { None = 0, Sufficient = 1, Insufficient = 2, Unacquired = 4, Locked = 8, Equipped = 16, Favorited = 32 }

    public partial class EntityFrame : RishElement<EntityFrameProps>, IMountingListener
    {
        public enum Size { Small, Medium, Large }

        private bool _isHovered;

        void IMountingListener.ElementDidMount()
        {
            UIState.OnInspectEntityModifierChanged += UIState_OnInspectEntityModifierChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnInspectEntityModifierChanged -= UIState_OnInspectEntityModifierChanged;
        }

        public EntityFrame()
        {
            RegisterCallback<HoverStartEvent>(OnHoverStart, EventPhase.AtTargetOnly);
            RegisterCallback<HoverEndEvent>(OnHoverEnd, EventPhase.AtTargetOnly);
        }

        protected override Element Render()
        {
            Element icon;
            if (Props.iconChar.IsEmpty && Props.iconSpriteAddress.IsEmpty)
            {
                icon = Element.Null;
            }
            else
            {
                var iconClass = new ClassName
                {
                    "entity-icon",
                    Props.placeholder
                        ? "alpha-50"
                        : null
                };
                icon = Props.iconChar.IsEmpty
                    ? Image.Create(className: iconClass, spriteAddress: Props.iconSpriteAddress)
                    : Icon.Create(className: iconClass, symbol: Props.iconChar, size: 4);
            }

            return AbstractFrame.Create(
                size: (AbstractFrame.Size)Props.size,
                tier: Props.tier,
                rarity: Props.rarity,
                icon: icon,
                quantity: Props.quantity,
                durability: Props.durability,
                maxDurability: Props.maxDurability,
                isNew: Props.isNew,
                badges: Props.badges,
                disabled: Props.disabled,
                error: Props.error,
                hovered: Props.hovered,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: Sappy.OnAction);
        }

        private void OnHoverStart(HoverStartEvent evt)
        {
            if (Props.inspectAction != null && UIState.IsInspectEntityModifierDown)
            {
                DynamicCursor.Set(CursorType.InspectEntity);
            }

            _isHovered = true;
        }

        private void OnHoverEnd(HoverEndEvent evt)
        {
            DynamicCursor.Set(CursorType.Normal);

            _isHovered = false;
        }

        private void UIState_OnInspectEntityModifierChanged(bool isDown)
        {
            if (!_isHovered || Props.inspectAction == null)
            {
                return;
            }

            DynamicCursor.Set(isDown ? CursorType.InspectEntity : CursorType.Normal);
        }

        [SapTarget]
        private void OnAction()
        {
            if (Props.inspectAction != null && UIState.IsInspectEntityModifierDown)
            {
                InspectAction();
                return;
            }

            Action();
        }
    }

    [RishValueType]
    public struct EntityFrameProps
    {
        public EntityFrame.Size size;
        public Tier? tier;
        public Rarity? rarity;
        public RishString iconChar;
        public RishString iconSpriteAddress;
        public QuantityRange quantity;
        public int? durability;
        public int? maxDurability;
        public bool isNew;
        public EntityBadges badges;
        public bool disabled;
        public bool error;
        public bool hovered;

        public bool selectable;
        public bool selected;
        public bool placeholder;

        public ButtonType buttonType;

        [IgnoreComparison]
        public Action action;

        [IgnoreComparison]
        public Action inspectAction;
    }
}