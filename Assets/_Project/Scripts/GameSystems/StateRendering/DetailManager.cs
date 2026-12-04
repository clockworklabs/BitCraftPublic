using UnityEngine;
using BitCraft;

public abstract class DetailManager : ScriptableObject
{
    public abstract void Render(HexCoordinates center, int radius);
}