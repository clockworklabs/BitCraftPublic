#if UNITY_EDITOR
using UnityEngine;

namespace BitCraft.Multiplatform.TextMeshPro
{
    public class EditorStyleSheetSetup : MonoBehaviour
    {
        private void Start()
        {
            StyleSheetManager.Setup(Multi.Platform);
        }

        private void OnDestroy()
        {
            StyleSheetManager.Clear();
        }
    }
}
#endif