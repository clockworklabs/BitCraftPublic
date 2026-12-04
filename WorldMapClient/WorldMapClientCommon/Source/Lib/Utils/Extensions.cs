namespace WorldMapClient.Source.Lib.Utils;

public static class Extensions
{
    public static Vector2 xz(this Vector3 v)
    {
        return new Vector2(v.x, v.z);
    }

    public static Vector3 xyz(this Vector2 v, float y = 0)
    {
        return new Vector3(v.x, y, v.y);
    }
}