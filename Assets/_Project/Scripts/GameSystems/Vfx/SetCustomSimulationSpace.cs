using System.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    [RequireComponent(typeof(ParticleSystem))]
    public class SetCustomSimulationSpace : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return new WaitUntil(() => Vfx.VfxObject != null);

            var ps = GetComponent<ParticleSystem>();
            var main = ps.main;

            if (main.simulationSpace == ParticleSystemSimulationSpace.World)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Custom;
                main.customSimulationSpace = Vfx.VfxObject.transform;
            }

            Destroy(this);
        }
    }
}