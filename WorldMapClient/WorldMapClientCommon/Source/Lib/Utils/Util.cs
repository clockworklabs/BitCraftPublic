namespace WorldMapClient.Source.Lib.Utils;

public static class Util
{
    public const float Rad2Deg = 57.29578f;

    public static float Max(params float[] values)
    {
        int num = values.Length;
        if (num == 0)
        {
            return 0f;
        }

        float num2 = values[0];
        for (int i = 1; i < num; i++)
        {
            if (values[i] > num2)
            {
                num2 = values[i];
            }
        }

        return num2;
    }

    public static float LerpUnclamped(float a, float b, float t)
    {
        return a + (b - a) * t;
    }

    public static double Lerp(double a, double b, double t)
    {
        return a + (b - a) * Math.Clamp(t, 0, 1);
    }

    public static bool Approximately(float a, float b)
    {
        return Math.Abs(b - a) < Max(1E-06f * Max(Math.Abs(a), Math.Abs(b)), float.Epsilon * 8f);
    }
    public static float Clamp01(float value)
    {
        if (value < 0f)
        {
            return 0f;
        }

        if (value > 1f)
        {
            return 1f;
        }

        return value;
    }
}