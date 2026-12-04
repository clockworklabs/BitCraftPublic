using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    [System.Serializable]
    public struct MovementSpeed
    {
        [HorizontalGroup(width: 90), HideLabel]
        public SurfaceType surfaceType;

        [HorizontalGroup(width: 50), HideLabel]
        public float speed;

        public MovementSpeed(SurfaceType surfaceType, float speed)
        {
            this.surfaceType = surfaceType;
            this.speed = speed;
        }

        public Spacetime.MovementSpeed ToSats()
        {
            return new Spacetime.MovementSpeed()
            {
                SurfaceType = surfaceType,
                Speed = speed,
            };
        }
    }
}