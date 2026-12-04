using System;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.VFX
{
    [Serializable]
    public struct VfxNode
    {
        public VfxReference vfx;

        [InlineButton("SpawnLocation", SdfIconType.Plus, "", ShowIf = "@this.location == null")]
        public Transform location;

        public bool IsValid => vfx.IsValid;

#if UNITY_EDITOR && ODIN_INSPECTOR
        private void SpawnLocation(InspectorProperty property)
        {
            var behaviour = property.SerializationRoot.ValueEntry.WeakSmartValue as MonoBehaviour;
            if (behaviour == null)
                return;

            GameObject obj = new GameObject("VfxNode");
            Transform t = obj.transform;
            t.SetParent(behaviour.transform);
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;

            location = t;
            
            EditorGUIUtility.PingObject(t);
        }
#endif
    }
}