using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class Pocket : RishElement<PocketProps, PocketState>, IMountingListener, IPropsListener<PocketProps>
    {
        public delegate void ItemDroppedEventHandler(UIPocketKey sourcePocket, UIPocketKey destPocket);

        public static event Action<UIPocketKey> OnItemDrag;
        public static event ItemDroppedEventHandler OnItemDropped;

        void IMountingListener.ElementDidMount() { }

        void IMountingListener.ElementWillUnmount() => PocketActions.Unregister(Props.pocketKey);

        void IPropsListener<PocketProps>.PropsDidChange(PocketProps? prev)
        {
            if (prev.HasValue)
            {
                var previousKey = prev.Value.pocketKey;
                if (previousKey.Equals(Props.pocketKey)) return;

                PocketActions.Unregister(previousKey);
            }

            PocketActions.Register(Props.pocketKey);
        }

        void IPropsListener<PocketProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var disabled = Props.disabled || Props.locked || State.dragging;

            var frame = disabled ? Props.disabledFrame : Props.frame;

            if (Props.pocketKey.type == UIPocketKey.Type.None)
            {
                return frame;
            }

            var dropArea = Props.disabled || Props.locked
                ? frame
                : DropArea<UIPocketKey>.Create(new DropAreaProps<UIPocketKey>
                {
                    dropAction = Sappy.OnDrop,
                    canDropAction = Sappy.CanDrop,
                    content = frame,
                    hoveredAcceptedContent = Props.hoveredFrame.IsValid ? Props.hoveredFrame : frame
                });

            if (Props.empty)
            {
                return dropArea;
            }

            var contextual = PocketContextual.Create(content: dropArea, pocketKey: Props.pocketKey);

            if (Props.disabled || Props.locked)
            {
                return contextual;
            }

            return Draggable<UIPocketKey>.Create(new DraggableProps<UIPocketKey>
            {
                info = Props.pocketKey,
                content = contextual,
                onDragAction = Sappy.OnDragStart,
                onDropAction = Sappy.OnDragEnd,
                draggedElement = Props.draggedFrame.IsValid ? Props.draggedFrame : Props.frame,
                dropNowhereAction = SappyProps.OnDropNowhere
            });
        }

        [SapTarget(typeof(Predicate<UIPocketKey>))]
        private bool CanDrop(UIPocketKey other)
        {
            if (Props.locked || other.type == UIPocketKey.Type.None || Props.pocketKey.type == UIPocketKey.Type.None || Props.pocketKey.IsCargo != other.IsCargo || RishUtils.SmartCompare(Props.pocketKey, other))
            {
                return false;
            }

            if (other.type == UIPocketKey.Type.Toolbelt)
            {
                // Toolbelt needs to swap against a tool or equipment
                var inventory = InventoryState.Get(Props.pocketKey.inventoryEntityId);
                var pocketContent = inventory?.GetPocketContents(Props.pocketKey.index);
                if (pocketContent?.ItemType == ItemType.Item)
                {
                    var pocketItemId = pocketContent.ItemId;
                    if (!ToolDesc.IsTool(pocketItemId) && !WeaponDesc.IsWeapon(pocketItemId))
                    {
                        // Cannot swap a toolbelt item with a non-tool
                        return false;
                    }
                }
            }

            return RishCanDrop(other);
        }

        [SapTarget]
        private void OnDrop(UIPocketKey other)
        {
            if (Props.locked || other.type == UIPocketKey.Type.None || Props.pocketKey.type == UIPocketKey.Type.None || RishUtils.SmartCompare(Props.pocketKey, other))
            {
                return;
            }

            OnItemDropped?.Invoke(other, Props.pocketKey);

            RishOnDrop(other);
        }

        [SapTarget]
        private void OnDragStart()
        {
            SetDragging(true);

            OnItemDrag?.Invoke(Props.pocketKey);
        }
        [SapTarget]
        private void OnDragEnd() => SetDragging(false);
    }

    [RishValueType]
    public struct PocketProps
    {
        public UIPocketKey pocketKey;

        public Element frame;
        public Element hoveredFrame;
        public Element disabledFrame;
        public Element draggedFrame;

        public bool empty;
        public bool disabled;
        public bool locked;

        [IgnoreComparison]
        public Func<UIPocketKey, bool> canDrop;
        [IgnoreComparison]
        public Action<UIPocketKey> onDrop;
        [IgnoreComparison]
        public Action onDropNowhere;
    }

    [RishValueType]
    public struct PocketState
    {
        public bool dragging;
    }
}