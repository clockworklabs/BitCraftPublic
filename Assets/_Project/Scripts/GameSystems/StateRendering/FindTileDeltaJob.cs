using BitCraft.Spacetime;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using BitCraft;

[BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
internal struct FindTileDeltaJob : IJob
{
    public float maxDistance;
    public HexCoordinates center;
    public OffsetCoordinates firstOffset;
    public int regionWidth;
    public int maxX;
    public int maxZ;
    public uint dimension;

    // In/Out
    public NativeHashMap<long, int> knownTiles;

    // Out
    public NativeHashSet<long> newTilesHashes;
    public NativeHashMap<long, int> deletedTilesHashes;

    internal FindTileDeltaJob(
        NativeHashMap<long, int> knownTiles,
        NativeHashSet<long> newTilesHashes,
        NativeHashMap<long, int> deletedTilesHashes
    )
    {
        this.knownTiles = knownTiles;
        this.newTilesHashes = newTilesHashes;
        this.deletedTilesHashes = deletedTilesHashes;

        maxDistance = default;
        center = default;
        firstOffset = default;
        regionWidth = default;
        maxX = default;
        maxZ = default;
        dimension = default;
    }

    public void Execute()
    {
        // Find all tiles that are now too far from the player
        NativeArray<long> keys = knownTiles.GetKeyArray(Allocator.Temp);
        for (int i = 0; i < keys.Length; i++)
        {
            var largeCoord = HexCoordinates.FromOffsetCoordinates(OffsetCoordinates.FromHashCode(keys[i], dimension));
            if (center.DistanceTo(largeCoord) > maxDistance)
            {
                deletedTilesHashes[keys[i]] = knownTiles[keys[i]];
                knownTiles.Remove(keys[i]);
            }
        }

        keys.Dispose();

        // Find all the new tiles in range
        int count = regionWidth * regionWidth;
        for (int index = 0; index < count; index++)
        {
            var regionX = index % regionWidth;
            var regionZ = index / regionWidth;
            var offset = firstOffset + new OffsetCoordinates(regionX, regionZ, dimension);

            var largeCoord = HexCoordinates.FromOffsetCoordinates(offset.X, offset.Z, dimension);
            if (center.DistanceTo(largeCoord) <= maxDistance)
            {
                var hash = largeCoord.GetLongHashCode();
                if (!knownTiles.ContainsKey(hash) && offset.X >= 0 && offset.X < maxX && offset.Z >= 0 && offset.Z < maxZ)
                {
                    knownTiles[hash] = 0; // biome will be assigned outside the job
                    newTilesHashes.Add(hash);
                }
            }
        }
    }
}