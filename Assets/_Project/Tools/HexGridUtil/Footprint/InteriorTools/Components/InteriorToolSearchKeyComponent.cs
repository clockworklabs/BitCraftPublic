using System.Linq;
using UnityEngine;

namespace HexGridUtil
{
    public class InteriorToolSearchKeyComponent : MonoBehaviour
    {
        public string[] Keys { get => this.keys; }

        [SerializeField]
        private string[] keys;

        public void SetKeys(params string[] keys)
        {
            this.keys = keys.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
        }
    }
}