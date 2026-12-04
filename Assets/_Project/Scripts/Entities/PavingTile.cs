using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public class PavingTileEntity : MonoBehaviour
{
    private SmallHexTile _location;
    private int _tileTypeId;

    public void Init(SmallHexTile location, int tileTypeId)
    {
        _location = location;
        _tileTypeId = tileTypeId;
    }

    public void Render()
    {
        transform.position = TerrainChunks.Position(_location);
    }
}