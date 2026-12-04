using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class ClaimTrackers
    {
        public partial class BuildingTile : RishElement<BuildingTileProps>
        {
            public enum Type { Bank, Marketplace, BuyingSupplies }

            [RequiresManagedContext]
            public static Element Bank => Create(type: Type.Bank);
            [RequiresManagedContext]
            public static Element Marketplace => Create(type: Type.Marketplace);
            [RequiresManagedContext]
            public static Element BuyingSupplies => Create(type: Type.BuyingSupplies);

            protected override Element Render() => SimpleTooltip.Create(
                text: Props.type switch
                {
                    Type.Bank => "Bank",
                    Type.Marketplace => "Marketplace",
                    Type.BuyingSupplies => "Buying Supplies"
                },
                content: Square.Create(
                    className: new ClassName
                    {
                        "themed",
                        "tint-indigo--10",
                        "align-items-center",
                        "justify-content-center"
                    },
                    radius: 1,
                    children: Icon.Create(
                        className: new ClassName
                        {
                            "themed",
                            "text-azure"
                        },
                        size: 3,
                        symbol: Props.type switch
                        {
                            Type.Bank => BasicIcons.HexcoinStack,
                            Type.Marketplace => BasicIcons.Swap,
                            Type.BuyingSupplies => BasicIcons.Supplies
                        })));
        }

        [RishValueType]
        public struct BuildingTileProps
        {
            public BuildingTile.Type type;
        }
    }
}