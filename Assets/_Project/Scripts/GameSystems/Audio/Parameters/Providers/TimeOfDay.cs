using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class TimeOfDay : ParamProvider
    {
        public override string OutputDescription => "Outputs the current time of day on a 24h basis.";

        protected override float DefaultTickInterval => 1.0f;

        protected override ParamProvider CreateClone()
        {
            return new TimeOfDay();
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            bool isDay = DayNightCycle.IsDay;
            float time;

            if (isDay)
            {
                time = Mathf.Lerp(6.0f, 18.0f, DayNightCycle.NormalizedDayTime);
            }
            else
            {
                time = Mathf.Lerp(18.0f, 30.0f, DayNightCycle.NormalizedNightTime);
                if (time > 24)
                    time -= 24;
            }

            SetParam(time);
        }
    }
}
