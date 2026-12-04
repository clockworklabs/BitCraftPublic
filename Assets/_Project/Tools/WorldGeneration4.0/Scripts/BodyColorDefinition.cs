using UnityEngine;

namespace BitCraft
{
    [CreateAssetMenu(fileName = "NewBodyColor", menuName = "BitCraft/BodyColorDefinition")]
    public class BodyColorDefinition : ScriptableObject
    {
        [SerializeField]
        private Color _color;
        public Color BodyColor => _color;
    }
}