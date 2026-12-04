using System;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VFXBench_SetWindDirection : MonoBehaviour
    {
        [Range(-180, 180)]
        public float windDirection;

        private void OnValidate()
        {
            WindSystem.DebugMode = true;
            WindSystem.DebugOutputRadians = windDirection * Mathf.Deg2Rad;
        }
    }
}