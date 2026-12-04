namespace WorldMapClient.Source.Lib.Utils;

public class RandomUtil
{
    private static System.Random random = new System.Random();

    public static float Range(float min, float max)
    {
        return (float)(random.NextDouble() * (max - min) + min);
    }

    public static int Range(int min, int max)
    {
        return random.Next(min, max);
    }

}