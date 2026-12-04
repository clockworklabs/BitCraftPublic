using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;

public class ReorganizeFilesWindow : EditorWindow
{
    private string prefabFolder = "Assets/YourPrefabFolder";
    private string materialDestinationFolder = "Assets/YourMaterialDestinationFolder";
    private string materialPrefix = "New_";
    private string materialSuffix = "_Modified";
    private string meshDestinationFolder = "Assets/YourMeshDestinationFolder";
    private string meshPrefix = "New_";
    private string meshSuffix = "_Modified";
    private string ignoreKeywords = "Shared,Obsolete"; // Default keywords to ignore

    [MenuItem("Tools/Reorganize Files Window")]
    public static void ShowWindow()
    {
        ReorganizeFilesWindow window = GetWindow<ReorganizeFilesWindow>();
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("Prefab Settings", EditorStyles.boldLabel);
        prefabFolder = EditorGUILayout.TextField("Prefab Folder", prefabFolder);
        materialDestinationFolder = EditorGUILayout.TextField("Material Destination Folder", materialDestinationFolder);
        materialPrefix = EditorGUILayout.TextField("Material Prefix", materialPrefix);
        materialSuffix = EditorGUILayout.TextField("Material Suffix", materialSuffix);

        GUILayout.Space(10);

        GUILayout.Label("Mesh Settings", EditorStyles.boldLabel);
        meshDestinationFolder = EditorGUILayout.TextField("Mesh Destination Folder", meshDestinationFolder);
        meshPrefix = EditorGUILayout.TextField("Mesh Prefix", meshPrefix);
        meshSuffix = EditorGUILayout.TextField("Mesh Suffix", meshSuffix);

        GUILayout.Space(10);

        GUILayout.Label("Ignore Files Containing Keywords", EditorStyles.boldLabel);
        ignoreKeywords = EditorGUILayout.TextField("Keywords to Ignore (comma-separated)", ignoreKeywords);

        if (GUILayout.Button("Reorganize"))
        {
            ReorganizeMaterialsAndMeshes();
        }
    }

    private void ReorganizeMaterialsAndMeshes()
    {
        string[] keywordsToIgnore = ignoreKeywords.Split(',').Select(k => k.Trim()).ToArray();

        string[] prefabPaths = Directory.GetFiles(prefabFolder, "*.prefab", SearchOption.AllDirectories);

        foreach (string prefabPath in prefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            if (prefab != null)
            {
                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);

                foreach (Renderer renderer in renderers)
                {
                    Material[] materials = renderer.sharedMaterials;

                    foreach (Material material in materials)
                    {
                        if (material != null)
                        {
                            string materialPath = AssetDatabase.GetAssetPath(material);
                            string materialName = Path.GetFileNameWithoutExtension(materialPath);

                            if (ShouldIgnore(materialName, keywordsToIgnore))
                            {
                                continue; // Skip files containing specified keywords
                            }

                            string materialExtension = Path.GetExtension(materialPath);
                            string newMaterialName = materialPrefix + RemovePrefixAndSuffix(materialName) + materialSuffix + materialExtension;
                            string newMaterialPath = materialDestinationFolder + "/" + newMaterialName;
                            AssetDatabase.MoveAsset(materialPath, newMaterialPath);
                        }
                    }

                    MeshFilter[] meshFilters = renderer.GetComponentsInChildren<MeshFilter>(true);

                    foreach (MeshFilter meshFilter in meshFilters)
                    {
                        Mesh mesh = meshFilter.sharedMesh;

                        if (mesh != null)
                        {
                            string meshPath = AssetDatabase.GetAssetPath(mesh);
                            string meshName = Path.GetFileNameWithoutExtension(meshPath);

                            if (ShouldIgnore(meshName, keywordsToIgnore))
                            {
                                continue; // Skip files containing specified keywords
                            }

                            string meshExtension = Path.GetExtension(meshPath);
                            string newMeshName = meshPrefix + RemovePrefixAndSuffix(meshName) + meshSuffix + meshExtension;
                            string newMeshPath = meshDestinationFolder + "/" + newMeshName;
                            AssetDatabase.MoveAsset(meshPath, newMeshPath);
                        }
                    }
                }
            }
        }

        AssetDatabase.Refresh();
    }

    private string RemovePrefixAndSuffix(string fileName)
    {
        if (fileName.StartsWith(materialPrefix))
        {
            fileName = fileName.Substring(materialPrefix.Length);
        }

        if (fileName.EndsWith(materialSuffix))
        {
            fileName = fileName.Substring(0, fileName.Length - materialSuffix.Length);
        }

        if (fileName.StartsWith(meshPrefix))
        {
            fileName = fileName.Substring(meshPrefix.Length);
        }

        if (fileName.EndsWith(meshSuffix))
        {
            fileName = fileName.Substring(0, fileName.Length - meshSuffix.Length);
        }

        return fileName;
    }

    private bool ShouldIgnore(string fileName, string[] keywordsToIgnore)
    {
        foreach (string keyword in keywordsToIgnore)
        {
            if (!string.IsNullOrEmpty(keyword) && fileName.Contains(keyword))
            {
                return true;
            }
        }
        return false;
    }
}