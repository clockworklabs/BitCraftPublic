using RishUI;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class PlaceableConcept : RishElement<PlaceableConceptProps>
    {
        protected override Element Render()
        {
            var placeable = SpacetimeService.conn.Db.PlaceableDesc.Id.Find(Props.id);
            if (placeable == null)
            {
                return AbstractFrame.Create(size: AbstractFrame.Size.Medium);
            }

            return EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                tier: placeable.Tier,
                rarity: placeable.Rarity,
                iconSpriteAddress: placeable.IconAssetName,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: OnAction);
        }

        private void OnAction() => Props.action?.Invoke();
    }

    [RishValueType]
    public struct PlaceableConceptProps
    {
        public int id;
        public bool selectable;
        public bool selected;
        public ButtonType buttonType;

        [IgnoreComparison]
        public System.Action action;
    }
}