using BitCraft.VFX;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft
{
    public class PrefabGroupDisplay : MonoBehaviour
    {
        public TMP_Text nameText;
        public Transform nameTextPlane;
        public Transform displaysParent;
        
        public void Setup(string groupName, Vector3 planeScale)
        {
            gameObject.name = groupName;
            nameText.text = groupName;
            nameText.rectTransform.sizeDelta = new Vector2(planeScale.z, planeScale.x);
            nameTextPlane.transform.localScale = planeScale;
        }
    }
}