using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BitCraft.StaticData;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft
{
    public abstract class StaticDataAudioMap<TEntry, TStaticData> : MappingObject<TEntry>
        where TEntry : MappingEntry, new()
        where TStaticData : StaticDataScriptableObject
    {
        public override string GetOrphanMessage(string key)
        {
            return $"No entry with a key of '{key}' was found in the {typeof(TStaticData).Name} table. You may want to delete this entry.";
        }

        protected abstract string GetKey(TStaticData row);

        protected virtual void OnRefreshClicked() { }

#if UNITY_EDITOR
        protected virtual void Editor_UpdateEntry(TEntry entry, TStaticData data) { }
        
        protected override List<string> Editor_GetKeys()
        {
            return StaticDataCache.Get(typeof(TStaticData)).
                Select(x => GetKey((TStaticData)x)).ToList();
        }

        protected override void Editor_OnBeforeRefresh()
        {
            base.Editor_OnBeforeRefresh();
            
            StaticDataCache.Refresh(typeof(TStaticData));
        }

        protected override void Editor_OnAfterRefresh()
        {
            base.Editor_OnAfterRefresh();

            foreach (var x in StaticDataCache.Get(typeof(TStaticData)).Cast<TStaticData>())
            {
                var entry = entries.FirstOrDefault(e => e.Key == GetKey(x));
                if (entry != null)
                {
                    Editor_UpdateEntry(entry, x);
                }
            }
        }
#endif
    }
}