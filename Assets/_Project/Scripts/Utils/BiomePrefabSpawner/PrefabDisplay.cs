using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft
{
    public class PrefabDisplay : MonoBehaviour
    {
        public TMP_Text nameText;
        public TMP_Text subText;
        public Transform displayPlane;


        public void Setup(GameObject prefab, float displaySize, string displayName, string subName)
        {
#if UNITY_EDITOR
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, transform);
            
            nameText.text = displayName;
            var textPos = nameText.transform.localPosition;
            textPos.z = 2 - displaySize / 2.0f;
            nameText.transform.localPosition = textPos;

            subText.text = subName;
            subText.gameObject.SetActive(!string.IsNullOrEmpty(subName));
            
            obj.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            displayPlane.transform.localScale = Vector3.one * displaySize / 10.0f;

            gameObject.name = $"Display - {{0}} [{{1}}]|~{prefab.name}|~{displayName}";
#endif
        }

    }
}