using UnityEngine;

namespace BitCraft.UI.Randy
{
    public interface IFlatObject
    {
        public Vector2 GetEulerAngles();
        public void SetLightingData(LightingData data);
    }
}