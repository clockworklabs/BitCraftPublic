using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Multiplatform
{
    public class Settings : ScriptableObject
    {
        private const string Path = "Assets/_Project/Settings/MultiplatformSettings.asset";

        [SerializeField]
        private List<SerializableType> types;
        public List<SerializableType> Types => types;

        private HashSet<Type> set;
        private HashSet<Type> Set
        {
            get
            {
                if (set == null)
                {
                    set = new HashSet<Type>();
                    foreach (var type in Types)
                    {
                        set.Add(type.Type);
                    }
                }

                return set;
            }
        }

        private static Settings GetOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<Settings>(Path);
            if (settings == null)
            {
                settings = CreateInstance<Settings>();

                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }

            return settings;
        }

        internal static SerializedObject GetSerializedObject()
        {
            return new SerializedObject(GetOrCreateSettings());
        }

        public void AddType<T>()
        {
            AddType(typeof(T));
        }

        public void AddType(Type type)
        {
            if (IsSet(type))
            {
                return;
            }

            Set.Add(type);
            types.Add(new SerializableType(type));
        }

        public void RemoveType<T>()
        {
            RemoveType(typeof(T));
        }

        public void RemoveType(Type type)
        {
            if (!IsSet(type))
            {
                return;
            }

            Set.Remove(type);
            var index = types.FindIndex(t => t.Type == type);
            if (index >= 0)
            {
                types.RemoveAt(index);
            }
        }

        public bool IsSet<T>()
        {
            return IsSet(typeof(T));
        }

        public bool IsSet(Type type)
        {
            return Set.Contains(type);
        }
    }
}