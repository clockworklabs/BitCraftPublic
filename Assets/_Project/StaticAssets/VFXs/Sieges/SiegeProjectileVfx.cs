using UnityEngine;

namespace BitCraft
{
    public class SiegeProjectileVfx : MonoBehaviour
    {
        [SerializeField]
        private Transform headToDisable;

        public void SetHeadActive(bool active)
        {
            headToDisable.gameObject.SetActive(active);
        }
    }
}