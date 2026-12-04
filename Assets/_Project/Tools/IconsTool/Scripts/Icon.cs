#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace BitCraft.IconsTool
{
    [ExecuteInEditMode]
    public class Icon : MonoBehaviour
    {
        [SerializeField]
        private Layer _layer;
        internal Layer Layer => _layer;

#if UNITY_EDITOR
        private void OnDestroy()
        {
            if (!Selection.Contains(gameObject))
            {
                return;
            }

            var layerSerializedObject = new SerializedObject(Layer);
            var index = -1;
            var iconsProperty = layerSerializedObject.FindProperty("_icons");
            for (int i = 0, n = iconsProperty.arraySize; i < n; i++)
            {
                if (iconsProperty.GetArrayElementAtIndex(i).objectReferenceValue != this)
                {
                    continue;
                }

                index = i;
                break;
            }

            if (index < 0)
            {
                return;
            }

            layerSerializedObject.Update();
            iconsProperty.DeleteArrayElementAtIndex(index);
            for (int i = index, n = iconsProperty.arraySize - 1; i < n; i++)
            {
                iconsProperty.GetArrayElementAtIndex(i).objectReferenceValue = iconsProperty.GetArrayElementAtIndex(i + 1).objectReferenceValue;
            }
            iconsProperty.arraySize--;
            layerSerializedObject.ApplyModifiedProperties();
        }
#endif
    }
}