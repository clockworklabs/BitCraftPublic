using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class AssetDatabaseExtensions
{
    public static T DeepFindAssetOfType<T>(string searchPath) where T : Object
    {
#if UNITY_EDITOR
        string typeName = GetTypeName(typeof(T));
        string[] searchPaths = new string[] { searchPath };
        string searchTerm = "t:" + typeName;

        string[] results = AssetDatabase.FindAssets(searchTerm, searchPaths);

        if (results.Length <= 0)
            return null;

        string foundPath = AssetDatabase.GUIDToAssetPath(results[0]);

        return AssetDatabase.LoadAssetAtPath<T>(foundPath);
#else
        return null;
#endif
    }

    public static IEnumerable<T> DeepFindAllAssetsOfType<T>(string searchPath) where T : Object
    {
#if UNITY_EDITOR
        string typeName = GetTypeName(typeof(T));
        string[] searchPaths = new string[] { searchPath };
        string searchTerm = "t:" + typeName;

        string[] results = AssetDatabase.FindAssets(searchTerm, searchPaths);

        if (results.Length <= 0)
            return null;

        var paths = from guid in results select AssetDatabase.GUIDToAssetPath(guid);

        return from path in paths select AssetDatabase.LoadAssetAtPath<T>(path);
#else
        return null;
#endif
    }

    public static IEnumerable<Object> DeepFindAllAssetsOfType(Type type, string searchPath)
    {
#if UNITY_EDITOR
        string typeName = GetTypeName(type);
        string[] searchPaths = { searchPath };
        string searchTerm = "t:" + typeName;

        string[] results = AssetDatabase.FindAssets(searchTerm, searchPaths);

        if (results.Length <= 0)
            return null;

        var paths = from guid in results select AssetDatabase.GUIDToAssetPath(guid);
        
        return from path in paths select AssetDatabase.LoadAssetAtPath(path, type);
#else
        return null;
#endif
    }

    public static string[] DeepFindAllAssetGuidsOfType(Type type, string searchPath)
    {
#if UNITY_EDITOR
        string typeName = GetTypeName(type);
        string[] searchPaths = { searchPath };
        string searchTerm = "t:" + typeName;

        return AssetDatabase.FindAssets(searchTerm, searchPaths);
#else
        return null;
#endif
    }

    public static T FindAssetWithSubstring<T>(string searchPath, string substring) where T : Object
    {
#if UNITY_EDITOR
        string typeName = GetTypeName(typeof(T));
        string[] searchPaths = new string[] { searchPath };
        string searchTerm = $"t:{typeName} {substring}";

        string[] results = AssetDatabase.FindAssets(searchTerm, searchPaths);

        if (results.Length <= 0)
            return null;

        string path = AssetDatabase.GUIDToAssetPath(results[0]);

        return AssetDatabase.LoadAssetAtPath<T>(path);
#else
        return null;
#endif
    }

    private static string GetTypeName(Type type)
    {
        // Unity why do you make me do this? What have I done to deserve this?
        if (type == typeof(GameObject))
        {
            return type.Name;
        }
        return type.FullName;
    }
}