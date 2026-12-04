using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public static class RentalTerminalCommon
    {
        public static long GetRentedDuration(uint dailyRent, uint paidRent, ulong evictionEnd)
        {
            if (evictionEnd > 0)
            {
                return ((long)evictionEnd / 1000) - ServerTime.CurrentTime;
            }

            return GetRentEndTimeSeconds(dailyRent, paidRent) * 1000;
        }

        private static long GetRentEndTimeSeconds(uint dailyRent, uint paidRent)
        {
            const int secondsInADay = 86400;
            var nextTick = ServerTime.NextTickFromSeconds(secondsInADay) / 1000;
            var endsIn = ComplexDropContainer.GetAmountDuration(paidRent, dailyRent, secondsInADay, nextTick);
            return endsIn;
        }

        private static int NextDailyTick(float timeOfDayCollection)
        {
            // Daily collections happen at specific times. If we have 2 days worth of supplies, we need to print 1 day + the hours left to the next daily tick
            if (!(timeOfDayCollection >= 0f)) return 0;

            const int secondsInADay = 86400;

            var now = (int)(ServerTime.CurrentTime / 1000);
            var startOfDay = now / secondsInADay * secondsInADay;
            var nextCollection = startOfDay + (int)(timeOfDayCollection * 60 * 60);
            if (nextCollection < now)
            {
                nextCollection += secondsInADay;
            }
            return nextCollection - now;
        }

    }
}