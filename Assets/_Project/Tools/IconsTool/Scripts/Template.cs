#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft.IconsTool
{
    public class Template : MonoBehaviour
    {
        private CanvasScaler _canvasScaler;
        private CanvasScaler CanvasScaler
        {
            get
            {
                if (_canvasScaler == null)
                {
                    _canvasScaler = GetComponent<CanvasScaler>();
                }

                return _canvasScaler;
            }
        }

        public Vector2Int Size
        {
            get
            {
                var resolution = CanvasScaler.referenceResolution;

                return new Vector2Int(Mathf.RoundToInt(resolution.x), Mathf.RoundToInt(resolution.y));
            }
        }
    }
}
#endif