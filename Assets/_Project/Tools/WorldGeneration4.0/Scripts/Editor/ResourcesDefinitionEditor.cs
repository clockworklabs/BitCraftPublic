using System.Collections.Generic;
using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Resources
{
    [CustomEditor(typeof(ResourceDefinition))]
    public class ResourcesDefinitionEditor : Editor
    {
        private SerializedProperty ScriptProperty { get; set; }
        private SerializedProperty DetailsProperty { get; set; }
        private SerializedProperty BiomesProperty { get; set; }

        private Texture2D PlusIcon { get; set; }
        private Texture2D MinusIcon { get; set; }

        private GenericMenu Menu { get; set; }
        private List<BiomeDefinition> AvailableBiomes { get; } = new List<BiomeDefinition>();
        private List<SerializedProperty> Biomes { get; } = new List<SerializedProperty>();

        private Editor _parametersEditor;

        private void OnEnable()
        {
            PlusIcon = EditorGUIUtility.IconContent("Toolbar Plus").image as Texture2D;
            MinusIcon = EditorGUIUtility.IconContent("Toolbar Minus").image as Texture2D;

            ScriptProperty = serializedObject.FindProperty("m_Script");
            DetailsProperty = serializedObject.FindProperty("_resourceDetails");
            BiomesProperty = serializedObject.FindProperty("_biomes");

            SetFilter(null);
        }

        private void OnDisable()
        {
            DestroyImmediate(_parametersEditor);
        }

        public void SetFilter(BiomesMapDefinition biomesMap)
        {
            var filter = biomesMap != null;

            Menu = new GenericMenu();
            if (filter)
            {
                AvailableBiomes.Clear();
                for (int i = 0, n = biomesMap.Count; i < n; i++)
                {
                    var biome = biomesMap.GetBiome(i);
                    AvailableBiomes.Add(biome);
                    Menu.AddItem(new GUIContent($"Add {ObjectNames.NicifyVariableName(biome.name)}"), false, () => AddBiome(biome));
                }
            }
            else
            {
                Menu.AddItem(new GUIContent("Add Biome"), false, () => AddBiome(null));
            }

            LoadBiomes();
        }

        private void LoadBiomes()
        {
            var filter = AvailableBiomes.Count > 0;

            Biomes.Clear();
            for (int i = 0, n = BiomesProperty.arraySize; i < n; i++)
            {
                var arrayElement = BiomesProperty.GetArrayElementAtIndex(i);
                if (filter)
                {
                    var biome = arrayElement.FindPropertyRelative("_biome").objectReferenceValue as BiomeDefinition;

                    var index = AvailableBiomes.IndexOf(biome);
                    if (index < 0)
                    {
                        continue;
                    }
                }

                Biomes.Add(arrayElement);
            }
        }

        public override void OnInspectorGUI()
        {
            GUI.enabled = false;
            EditorGUILayout.PropertyField(ScriptProperty);
            GUI.enabled = true;

            serializedObject.Update();

            EditorGUILayout.PropertyField(DetailsProperty);

            if (Biomes.Count > 0)
            {
                for (int i = 0, n = Biomes.Count; i < n; i++)
                {
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                    var arrayElement = Biomes[i];

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.PropertyField(arrayElement.FindPropertyRelative("_biome"), GUIContent.none);
                    GUILayout.FlexibleSpace();
                    var inspect = true;
                    if (GUILayout.Button(MinusIcon))
                    {
                        inspect = false;

                        RemoveBiome(i);
                        i--;
                        n--;
                    }
                    EditorGUILayout.EndHorizontal();

                    if (inspect)
                    {
                        EditorGUI.indentLevel++;
                        EditorGUILayout.PropertyField(arrayElement.FindPropertyRelative("_chance"));
                        EditorGUILayout.PropertyField(arrayElement.FindPropertyRelative("_noiseThreshold"));
                        EditorGUILayout.PropertyField(arrayElement.FindPropertyRelative("_noise"));
                        EditorGUI.indentLevel--;
                    }

                    EditorGUILayout.EndVertical();
                }
            }
            else
            {
                EditorGUILayout.LabelField("No biomes");
            }

            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button(PlusIcon))
            {
                Menu.ShowAsContext();
            }

            EditorGUILayout.EndHorizontal();

            serializedObject.ApplyModifiedProperties();
        }

        private void AddBiome(BiomeDefinition biome)
        {
            for (int i = 0, n = BiomesProperty.arraySize; i < n; i++)
            {
                if (BiomesProperty.GetArrayElementAtIndex(i).FindPropertyRelative("_biome").objectReferenceValue == biome)
                {
                    return;
                }
            }

            serializedObject.Update();

            var index = BiomesProperty.arraySize;
            BiomesProperty.InsertArrayElementAtIndex(index);
            var property = BiomesProperty.GetArrayElementAtIndex(index);
            property.FindPropertyRelative("_biome").objectReferenceValue = biome;

            serializedObject.ApplyModifiedProperties();

            if (AvailableBiomes.Count <= 0 || AvailableBiomes.Contains(biome))
            {
                Biomes.Add(property);
            }
        }

        private void RemoveBiome(int index)
        {
            var biome = Biomes[index].FindPropertyRelative("_biome").objectReferenceValue;

            for (int i = 0, n = BiomesProperty.arraySize; i < n; i++)
            {
                if (BiomesProperty.GetArrayElementAtIndex(i).FindPropertyRelative("_biome").objectReferenceValue != biome)
                {
                    continue;
                }

                serializedObject.Update();
                BiomesProperty.DeleteArrayElementAtIndex(i);
                serializedObject.ApplyModifiedProperties();

                break;
            }

            LoadBiomes();
        }
    }
}