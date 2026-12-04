using WorldMapClient.Source.Lib.Utils;

public static class Vector3Extension
{
    public static Vector2 Flatten(this Vector3 v) => new(v.x, v.z);

}