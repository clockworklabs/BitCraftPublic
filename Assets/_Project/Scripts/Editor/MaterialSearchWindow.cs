using UnityEngine;
using UnityEditor;

public class MaterialSearchWindow : EditorWindow
{
    private Shader shaderToSearch;
    private string variableName;
    private float variableValue;

    [MenuItem("Window/Material Search Window")]
    public static void ShowWindow()
    {
        GetWindow<MaterialSearchWindow>("Material Search Window");
    }

    void OnGUI()
    {
        GUILayout.Label("Material Search Settings", EditorStyles.boldLabel);

        shaderToSearch = (Shader)EditorGUILayout.ObjectField("Shader To Search:", shaderToSearch, typeof(Shader), false);
        variableName = EditorGUILayout.TextField("Variable Name:", variableName);
        variableValue = EditorGUILayout.FloatField("Variable Value:", variableValue);

        if (GUILayout.Button("Search and Set"))
        {
            SearchAndSetMaterials();
        }
    }

    void SearchAndSetMaterials()
    {
        if (shaderToSearch == null)
        {
            Debug.LogError("Please select a shader to search.");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Material");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material.shader == shaderToSearch)
            {
                if (material.HasProperty(variableName))
                {
                    float currentValue = material.GetFloat(variableName);

                    if (currentValue != variableValue)
                    {
                        material.SetFloat(variableName, variableValue);
                        EditorUtility.SetDirty(material);
                    }
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Materials updated successfully.");
    }
}
