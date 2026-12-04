using BitCraft.Spacetime;
using SkiaSharp;
using WorldMapClientCommon.Source.WorldMap.Utilities;
using Global = BitCraft.Global;

namespace WorldMapClientCommon.Source.WorldMap.Samples;

public static class EmpireDataSamples
{
    private static readonly List<EmpireColorDesc> EmpireColors = [
        new EmpireColorDesc(1,  (ulong)SKColor.Parse("#8080ff").ToArgb(), null),
        new EmpireColorDesc(2,  (ulong)SKColor.Parse("#0e0e55").ToArgb(), null),
    ];

    public static readonly List<(Global.EmpireState, Global.EmpireEmblemState)> Empires =
    [
        (
            new Global.EmpireState()
            {
                EntityId = 1, Name = "Maine", 
            },
            new Global.EmpireEmblemState()
            {
                Color1Id = 1, Color2Id = 2,
            }
        )
    ];

    public static readonly List<Global.EmpireChunkState> EmpireChunks =
    [
        new()
        {
            ChunkIndex = 14005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14006,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14007,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14008,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14009,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14010,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14011,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14012,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14013,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14014,
            EmpireEntityId = 1
        },
        
          new()
        {
            ChunkIndex = 14005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14006,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14007,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14008,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14009,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14010,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14011,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14012,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14013,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 14014,
            EmpireEntityId = 1
        },
        
        //ROW
        new()
        {
            ChunkIndex = 17005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 17006,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 17007,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 17008,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 17009,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 17010,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 17011,
            EmpireEntityId = 1
        },
        
        //AREA ROW
        new()
        {
            ChunkIndex = 18005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 18006,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 18007,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 18008,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 18009,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 18010,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 18011,
            EmpireEntityId = 1
        },
        
        //COLUMN
        new()
        {
            ChunkIndex = 05005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 06005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 07005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 08005,
            EmpireEntityId = 1
        },
        new()
        {
            ChunkIndex = 09005,
            EmpireEntityId = 1
        },
        
        new()
        {
            ChunkIndex = 10005,
            EmpireEntityId = 1
        },
        
        new()
        {
            ChunkIndex = 11005,
            EmpireEntityId = 1
        },
    ];

    public static SKColor GetEmpireColor(int colorIndex)
    {
        var color =  EmpireColors.FirstOrDefault(a=>a.Id == colorIndex);
        return color != null ? ColorUtilities.FromArgb((int)color.ColorArgb) : SKColors.Black;
    }

    public static Global.EmpireState GetEmpire(ulong empireEntityId)
    {
        return Empires.FirstOrDefault(a=>a.Item1.EntityId == empireEntityId).Item1;
    }
}