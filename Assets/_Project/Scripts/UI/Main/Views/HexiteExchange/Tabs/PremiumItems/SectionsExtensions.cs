namespace BitCraft.UI.Randy
{
    public static class SectionsExtensions
    {
        public static string GetTitle(this HexiteExchange.PremiumItemsSection section) => section switch
        {
            HexiteExchange.PremiumItemsSection.Featured => "Featured",
            HexiteExchange.PremiumItemsSection.Bundles => "Bundles",
            HexiteExchange.PremiumItemsSection.Clothing => "Clothing",
            HexiteExchange.PremiumItemsSection.Pets => "Pets",
            HexiteExchange.PremiumItemsSection.Decor => "Decor",
            HexiteExchange.PremiumItemsSection.Emotes => "Emotes",
            HexiteExchange.PremiumItemsSection.Other => "Other"
        };

        public static string GetIcon(this HexiteExchange.PremiumItemsSection section) => section switch
        {
            HexiteExchange.PremiumItemsSection.Featured => SimplifiedIcons.Featured,
            HexiteExchange.PremiumItemsSection.Bundles => SimplifiedIcons.Stockpile,
            HexiteExchange.PremiumItemsSection.Clothing => SimplifiedIcons.Shirt,
            HexiteExchange.PremiumItemsSection.Pets => SimplifiedIcons.Creatures,
            HexiteExchange.PremiumItemsSection.Decor => SimplifiedIcons.Buildings,
            HexiteExchange.PremiumItemsSection.Emotes => SimplifiedIcons.EmotesLarge,
            HexiteExchange.PremiumItemsSection.Other => SimplifiedIcons.More,
            _ => SimplifiedIcons.Placeholder
        };
    }
}