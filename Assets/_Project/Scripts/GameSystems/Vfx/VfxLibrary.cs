using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.VirtualTexturing;

namespace BitCraft.VFX
{
    public class VfxLibrary : ScriptableObject
    {
        public const string LibraryPath = "Assets/_Project/StaticAssets/Prefabs/Vfx";

        [Serializable]
        public class Entry
        {
            public string key;
            public GameObject prefab;

            [NonSerialized] public int KeyHash;
        }

        [SerializeField, ListDrawerSettings(ListElementLabelName = "key", ShowFoldout = false)]
        [ListElementInlineButton("Select", "", SdfIconType.Cursor), Searchable]
        public List<Entry> entries;

        private Dictionary<string, Entry> _index;

        public bool TryGet(string id, out Entry entry)
        {
            if (_index == null)
                CreateDictionary();

            return _index.TryGetValue(id, out entry);
        }

        private void CreateDictionary()
        {
            foreach (var entry in entries)
                entry.KeyHash = entry.key.GetHashCode();

            _index = entries.ToDictionary(entry => entry.key);
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        public static VfxLibrary Asset => AssetDatabaseExtensions.DeepFindAssetOfType<VfxLibrary>(Vfx.VfxSOPath);

        
        [Button("Refresh", Icon = SdfIconType.ArrowClockwise, ButtonHeight = 30, ButtonAlignment = 0),
         PropertyOrder(-1), HorizontalGroup("Buttons", width:110)]
        public void Refresh()
        {
            bool dirty = false;
            
            var prefabs = AssetDatabaseExtensions.DeepFindAllAssetsOfType<GameObject>(LibraryPath);
            foreach (var prefab in prefabs)
            {
                if (entries.Any(e => e.prefab == prefab))
                    continue;

                entries.Add(new Entry() { key = prefab.name, prefab = prefab });
                dirty = true;
            }

            for(int i = entries.Count - 1; i >= 0; i--)
            {
                if (!entries[i].prefab)
                {
                    entries.RemoveAt(i);
                    dirty = true;
                }
            }

            if (dirty)
            {
                EditorUtility.SetDirty(this);
                AssetDatabase.SaveAssets();
            }

            if (dirty || _index == null)
            {
                CreateDictionary();
            }
        }
        
        private void Select(int index, Entry element)
        {
            Sirenix.Utilities.Editor.GUIHelper.PingObject(element.prefab);
        }
#endif
    }
}