using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.Audio
{
    public class PointSourceEntities : ScriptableObject
    {
        [ListDrawerSettings(IsReadOnly = true, ShowFoldout = false)]
        public List<GameObject> Entities;

        public void Add(GameObject entity)
        {
            if (!Entities.Contains(entity))
                Entities.Add(entity);
        }

        public void Remove(GameObject entity)
        {
            if (Entities.Contains(entity))
                Entities.Remove(entity);
        }

#if UNITY_EDITOR
        public static PointSourceEntities LoadFromAssetDatabase()
        {
            return AssetDatabaseExtensions.DeepFindAssetOfType<PointSourceEntities>(Audio.AudioSOPath); ;
        }

        [Button(Icon = SdfIconType.ArrowClockwise)]
        public void Refresh()
        {
            Entities = new List<GameObject>
                (
                     AssetDatabase.GetAllAssetPaths()
                    .Where(x => x.StartsWith("Assets/_Project/StaticAssets/"))
                    .Where(x => x.EndsWith(".prefab"))
                    .Select(x => AssetDatabase.LoadAssetAtPath<GameObject>(x))
                    .Where(x => x.GetComponentInChildren<PointSourceEntity>())
                );
        }

#endif
    }
}