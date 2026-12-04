using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class BundleItem : RishElement<BundleItemProps>
    {
        protected override Element Render() => Props.quantity <= 1
            ? CollectibleConcept.Create(
                key: (ulong)Props.id,
                id: Props.id,
                selectable: Props.selectable,
                action: Sappy.DoAction,
                badges: Props.selected ? EntityBadges.Equipped : EntityBadges.None) 
            : CollectibleInstance.Create(
                key: (ulong)Props.id,
                id: Props.id,
                selectable: Props.selectable,
                action: Sappy.DoAction,
                badges: Props.selected ? EntityBadges.Equipped : EntityBadges.None,
                quantity: Props.quantity);

        [SapTarget]
        public void DoAction()
        {
            if (!Props.selectable) return;
            Action(Props.id);
        }
    }

    [RishValueType]
    public struct BundleItemProps
    {
        public int id;
        public int quantity;
        public bool selectable;
        public bool selected;
        
        public Action<int> action;
    }
}