using System;
using UnityEngine;

namespace BitCraft.VFX.Emitters
{
    public class WindvaneVfx : MonoBehaviour
    {
        private void Update()
        {
            transform.forward = WindSystem.GetDirection(transform.position); ;
        }
    }
}