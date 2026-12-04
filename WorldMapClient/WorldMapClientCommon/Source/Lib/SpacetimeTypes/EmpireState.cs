using SkiaSharp;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace BitCraft.Global;

public partial class EmpireState
{
    public static IEnumerable<(Global.EmpireState, EmpireEmblemState)> Enumerator =>
        SpacetimeService.GlobalConnection.Db.EmpireState.Iter().Select(a => (a, SpacetimeService.GlobalConnection.Db.EmpireEmblemState.EntityId.Find(a.EntityId)));

    public Global.EmpireEmblemState Emblem => SpacetimeService.GlobalConnection.Db.EmpireEmblemState.EntityId.Find(EntityId)!;

    public SKColor Color1 => ColorUtilities.FromArgb((int)SpacetimeService.Connections.Values
                                                               .Select(a =>
                                                                   a.Db.EmpireColorDesc.Id.Find(Emblem.Color1Id))
                                                               .FirstOrDefault(a=>a != null).ColorArgb);

    public SKColor Color2 => ColorUtilities.FromArgb((int)SpacetimeService.Connections.Values
                                                                          .Select(a => a.Db.EmpireColorDesc.Id.Find(Emblem.Color2Id))
                                                                          .FirstOrDefault(a => a != null).ColorArgb);

    public static EmpireState Get(ulong entityId) => SpacetimeService.GlobalConnection.Db.EmpireState.EntityId.Find(entityId);
    public static bool TryGet(ulong entityId, out EmpireState result)
    {
        result = Get(entityId);
        return result != null;
    }

    public static EmpireState GetByCapitalBuildingEntityId(ulong entityId) => SpacetimeService.GlobalConnection.Db.EmpireState.CapitalBuildingEntityId.Find(entityId);
    public static bool TryGetByCapitalBuildingEntityId(ulong entityId, out EmpireState result)
    {
        result = GetByCapitalBuildingEntityId(entityId);
        return result != null;
    }
}