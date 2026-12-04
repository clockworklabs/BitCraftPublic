public class DayNightCycle
{
    public static float TimeOfDay { get; private set; }
    private static float TimeOfDay_Live
    {
        get
        {
            if (Dimensions.CurrentDimensionId != Dimensions.OVERWORLD)
            {
                return BitCraft.Spacetime.ParametersDesc.Values.Daytime / 2;
            }
            var lengthOfDay = (BitCraft.Spacetime.ParametersDesc.Values.Daytime + BitCraft.Spacetime.ParametersDesc.Values.Nighttime);
            return (float)((ServerTime.CurrentTime) * 0.001 % lengthOfDay);
        }
    }

    public static float NormalizedTimeOfDay { get; private set; }
    private static float NormalizedTimeOfDay_Live
    {
        get
        {
            var lengthOfDay = (BitCraft.Spacetime.ParametersDesc.Values.Daytime + BitCraft.Spacetime.ParametersDesc.Values.Nighttime);
            return TimeOfDay / lengthOfDay;
        }
    }

    public static float NormalizedDayTime { get; private set; }
    private static float NormalizedDayTime_Live
    {
        get
        {
            if (!IsDay)
            {
                return -1f;
            }
            return TimeOfDay / BitCraft.Spacetime.ParametersDesc.Values.Daytime;
        }
    }

    public static float NormalizedNightTime { get; private set; }
    private static float NormalizedNightTime_Live
    {
        get
        {
            if (IsDay)
            {
                return -1f;
            }
            return (TimeOfDay - BitCraft.Spacetime.ParametersDesc.Values.Daytime) / BitCraft.Spacetime.ParametersDesc.Values.Nighttime;
        }
    }

    public static bool IsDay { get; private set; }
    private static bool IsDay_Live
    {
        get
        {
            return TimeOfDay < BitCraft.Spacetime.ParametersDesc.Values.Daytime;
        }
    }

    public static void UpdateCachedValues()
    {
        TimeOfDay = TimeOfDay_Live;
        IsDay = IsDay_Live;
        NormalizedTimeOfDay = NormalizedTimeOfDay_Live;
        NormalizedDayTime = NormalizedDayTime_Live;
        NormalizedNightTime = NormalizedNightTime_Live;
    }
}