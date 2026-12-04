using System;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace BitCraft.VFX
{
    public class VfxInitializer : MonoBehaviour
    {
        [SerializeField]
        private VfxLibrary vfxLibrary;

        private void Start()
        {
            Vfx.Init(vfxLibrary);
        }
    }
}