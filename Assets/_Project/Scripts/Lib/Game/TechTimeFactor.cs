using UnityEngine;
using BitCraft.Spacetime;

public class TechTimeFactor
{
    private static float CalculateTimeFactor(float techPowerDelta)
    {
        //transform to float range of [0, 2]
        var modifiedTechPowerDelta = 1 + techPowerDelta / 100;
        float speedFactor = 1;
        if (techPowerDelta < 0)
        {
            //equipment level is below desired level
            speedFactor = Mathf.Pow(modifiedTechPowerDelta, ParametersDesc.Values.TechTimePowerExponent);
        }
        else
        {
            //equipment level is above desired level
            speedFactor = Mathf.Log(modifiedTechPowerDelta, ParametersDesc.Values.TechTimeLogBase) + 1;
        }

        return 1 / speedFactor;
    }

    public static float GetTimeFactor(float techPower, float desiredPower)
    {
        //should be between range [-80, 80]
        var techPowerDelta = techPower - desiredPower;
        return CalculateTimeFactor(techPowerDelta);
    }
}