using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class DeconstructRefund : ScriptableObject
    {
        [Range(0,1)]
        [InfoBox("Note that this is a global factor shared by all deconstruct recipes.")]
        public float refundFactor;
    }
}