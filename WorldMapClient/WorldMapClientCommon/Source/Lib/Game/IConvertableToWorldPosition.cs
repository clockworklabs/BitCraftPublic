using WorldMapClient.Source.Lib.Utils;

namespace BitCraft
{
    internal interface IConvertableToWorldPosition
    {
        Vector3 ToWorldPosition();
        Vector2 ToWorldPosition2();
    }
}