using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class PlaceableConcept : RishElement<PlaceableConceptProps>
        {
            protected override Element Render()
            {
                var placeable = SpacetimeService.conn.Db.PlaceableDesc.Id.Find(Props.id);
                if (placeable == null) return Element.Null;

                return SimpleTooltip.Create(
                    content: BitCraft.UI.Randy.EntityFrame.Create(
                        size: BitCraft.UI.Randy.EntityFrame.Size.Medium,
                        tier: placeable.Tier,
                        rarity: placeable.Rarity,
                        iconSpriteAddress: placeable.IconAssetName,
                        selectable: true,
                        selected: Props.selected,
                        action: OnClicked),
                    text: $"{{0}}\n{{1}}|~{placeable.Name}|~{placeable.Description}",
                    showTip: true);
            }

            private void OnClicked() => Props.action?.Invoke();
        }

        [RishValueType]
        public struct PlaceableConceptProps
        {
            public int id;
            public bool selected;
            [IgnoreComparison]
            public Action action;
        }
    }
}