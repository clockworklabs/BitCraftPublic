using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.StaticData
{
    public class PointGroup : ScriptableObject
    {
        [LabelText("Name"), DelayedProperty, ShowInInspector, PropertyOrder(-1)]
        public string GroupName
        {
            get => name;
            set
            {
                name = value;

#if UNITY_EDITOR
                var path = AssetDatabase.GetAssetPath(this);
                if (string.IsNullOrWhiteSpace(path))
                {
                    return;
                }
                AssetDatabase.RenameAsset(path, name);
#endif
            }
        }
        public float points;
    }
}