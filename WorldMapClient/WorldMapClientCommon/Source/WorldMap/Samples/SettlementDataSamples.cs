using BitCraft.Spacetime;

namespace WorldMapClientCommon.Source.WorldMap.Samples;

public static class SettlementDataSamples
{
    public static Dictionary<ulong, (ClaimState, ClaimLocalState)> ClaimDescriptionStates =
        new()
        {
            {
                1, (new ClaimState()
                {
                    Name = "Portland",
                }, 
                new ClaimLocalState()
                {
                    BuildingDescriptionId = 405,
                    Location = new OffsetCoordinatesSmallMessage()
                    {
                        X = 400,
                        Z = 300,
                    }
                })
            }
        };
}