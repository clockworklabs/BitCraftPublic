using BitCraft.Spacetime;

namespace BotClient.Bots.Archetypes;

public class WildernessBuilder(BitCraft.Global.DbConnection globalConnection, DbConnection regionConnection, ulong entityId) : BaseBuilder(globalConnection, regionConnection, entityId, AppSettings.Instance.WildernessBuilderActions);