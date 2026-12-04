public static class ScheduleAtExtension
{

    public static bool IsDone(this SpacetimeDB.ScheduleAt sch) => sch.EndTime() <= ServerTime.CurrentTime;

    public static float SecondsLeft(this SpacetimeDB.ScheduleAt sch)
    {
        if (!sch.IsDone())
        {
            var endTime = sch.EndTime();
            return (endTime - ServerTime.CurrentTime) / 1000f;
        }
        return 0;
    }

    public static long EndTime(this SpacetimeDB.ScheduleAt sch)
    {
        if (sch is SpacetimeDB.ScheduleAt.Interval(var interval))
        {
            return interval.Microseconds / 1000;
        }
        if (sch is SpacetimeDB.ScheduleAt.Time(var time))
        {
            return time.MicrosecondsSinceUnixEpoch / 1000;
        }
        // Repeating timers aren't supported
        return 0;
    }
}