
using BitCraft.Spacetime;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class MapIcons
{
    private static readonly Random _random = new Random();

    public static Dictionary<int, string> BuildingIcons = new()
    {
        {405, Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-settlement-icon.png")}, //claim
        {90000, Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-capital-icon.png")}, //capital
    };

    public static string GetBuildingIcon(int buildingId)
    {
        return BuildingIcons.GetValueOrDefault(buildingId, BuildingIcons[405]);
    }

    private static readonly Dictionary<int, List<string>> ForestIcons = new()
    {
        {(int)Biome.SnowyPeaks, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-arctic.png"),
        ] },
        
        {(int)Biome.Swamp, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-swamp.png"),
        ] },
        
        {(int)Biome.Tundra, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-tundra.png"),
        ] },
        
        {(int)Biome.CalmForest, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-calmforest.png"),
        ] },
        
        {(int)Biome.BreezyPlains, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-breezyplains.png"),
        ] },
        
        {(int)Biome.SafeMeadows, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-meadows.png"),
        ] },
        
        {(int)Biome.PineWoods, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-pineforest.png"),
        ] },
        
        {(int)Biome.Desert, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-desert.png"),
        ] },
        
        {(int)Biome.Canyon, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-canyon.png"),
        ] },
        
        {(int)Biome.AutumnForest, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-autumnforest.png"),
        ] },
        
        {(int)Biome.Cave, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-canyon.png"),
        ] },
        
        {(int)Biome.Jungle, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-jungle.png"),
        ] },
                
        {(int)Biome.Sapwoods, 
        [
            Path.Combine(AppContext.BaseDirectory, "Resources", "Icons", "map-asset-tree-01-talltrees.png"),
        ] },
    };

    public static bool GetForestIcon(Biome biome, out string iconPath)
    {
        if (ForestIcons.TryGetValue((int)biome, out var icons))
        {
            iconPath = icons[_random.Next(icons.Count)];
            return true;
        }

        iconPath = "";
        return false;
    }
}