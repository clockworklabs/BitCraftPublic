using UnityEditor;
using UnityEngine;
using System.IO;
using System;

public class MaterialCreator
{
    [MenuItem("BitCraft/Materials/Generate Materials From Textures")]
    private static void GenerateMaterials()
    {
        string path = EditorUtility.OpenFolderPanel("Choose Texture Folder", "Assets/_Project/StaticAssets", "");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        string materialName = EditorUtility.OpenFilePanel("Choose Source Material", "Assets/_Project/StaticAssets", "mat");
        if (string.IsNullOrEmpty(materialName))
        {
            return;
        }

        materialName = materialName[materialName.IndexOf("Assets/_Project")..];
        var defaultMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialName);
        if (defaultMaterial == null)
        {
            Debug.LogError($"Failed to load material: {materialName}");
            return;
        }

        string[] files = Directory.GetFiles(path);
        var pathInAssets = path[path.IndexOf("Assets/_Project")..];
        foreach (string file in files)
        {
            if (file.EndsWith(".png") || file.EndsWith(".TGA"))
            {
                var split = file.Split(new char[] { '/', '\\' }, StringSplitOptions.None);
                var name = split[^1].Split(".")[0];
                var material = new Material(defaultMaterial);

                var texturePath = file[file.IndexOf("Assets/_Project")..];
                var texture = AssetDatabase.LoadAssetAtPath<Texture>(texturePath);
                material.SetTexture("MainTex", texture);
                AssetDatabase.CreateAsset(material, $"{pathInAssets}/{name}.mat");
            }
        }

        AssetDatabase.SaveAssets();
    }
}