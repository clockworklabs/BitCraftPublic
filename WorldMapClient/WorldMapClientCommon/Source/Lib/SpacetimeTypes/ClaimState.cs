namespace BitCraft.Spacetime;

public partial class ClaimState
{
    public static IEnumerable<KeyValuePair<ulong, (ClaimState, ClaimLocalState)>> Enumerator =>
        SpacetimeService.Connections.Values.SelectMany(a => a.Db.ClaimState.Iter().Select(b => KeyValuePair.Create(b.EntityId, (b, a.Db.ClaimLocalState.EntityId.Find(b.EntityId)!))));
}