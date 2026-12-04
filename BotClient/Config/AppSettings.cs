namespace BotClient;

public class AppSettings
{
    public static AppSettings Instance { get; set; }
    public ulong DebugEntityId { get; set; }
    public string Environment { get; set; }
    public bool UseApiServer { get; set; }
    public string ApiServerUri { get; set; }
    public string GlobalModuleUri { get; set; }
    public string GlobalModuleName { get; set; }
    public int WandererCount { get; set; }
    public int GathererCount { get; set; }
    public int CrafterCount { get; set; }
    public int WildernessBuilderCount { get; set; }
    public int CirclePaverCount { get; set; }
    public int WaystoneTeleporterCount { get; set; }
    public int MinConnectionDurationSeconds { get; set; }
    public int MaxConnectionDurationSeconds { get; set; }
    public int ReconnectDelaySeconds { get; set; }
    public short[][] Spawns { get; set; }
    public int[] WanderDestination { get; set; }
    public int FoodItemId { get; set; }
    public int[] GathererActions { get; set; }
    public int[] CrafterActions { get; set; }
    public int[] WildernessBuilderActions { get; set; }
    public int[] CirclePaverActions { get; set; }
    public int[][] CollectibleSets { get; set; }
    public int[] CollectiblePets { get; set; }
}
