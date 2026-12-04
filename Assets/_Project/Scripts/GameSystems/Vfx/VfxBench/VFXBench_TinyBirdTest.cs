using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VFXBench_TinyBirdTest : MonoBehaviour
    {
        [SerializeField]
        private Transform spawnPoint;

        private TinyBirdFlock _flock;
        
        [Button]
        public void SpawnBirds()
        {
            _flock = TinyBirdManager.Instance.SpawnFlock(spawnPoint.position);
        }

        [Button]
        public void Scatter()
        {
            _flock.ScatterBirds(Vector3.right);
        }
        
        [Button]
        public void DespawnBirds()
        {
            _flock.GetComponent<VfxInstance>().ReleaseImmediate();
        }
    }
}