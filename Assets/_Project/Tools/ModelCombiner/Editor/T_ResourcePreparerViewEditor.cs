using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using float4 = Unity.Mathematics.float4;

namespace BitCraft
{
    [CustomEditor(typeof(T_ResourcePreparerView))]
    public class T_ResourcePreparerViewEditor : Editor
    {
        public T_ResourcePreparer ResourcePreparer;

        public void OnEnable()
        {
            ResourcePreparer = ((T_ResourcePreparerView)target).GetComponent<T_ResourcePreparer>();
            // ResetInstances();
        }

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();

            var view = (T_ResourcePreparerView)target;

            if(EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
            }
            
            GUILayout.Label("This tool optimizes prefabs for BitCraft.\n\n" +
                            "<b>Instructions</b>:\n" +
                            $"1) First, drag in a prefab as a child of {ResourcePreparer.Container.name}, which you wish to prepare.\n" +
                            "2) Then, press <i>Prepare Resource</i> to combine model meshes, clean up LOD's and unused scripts, and configure trees.\n" +
                            "3) Finally, press <i>Apply Changes to Prefab</i> to apply changes to the prefab, or <i>Revert Changes</i> to revert changes.\n" +
                            "\n<b>Tip</b>: To ignore an object during model combine, " +
                            "add it to the <i>T_ResourcePreparer</i>'s <i>Mesh Filters to Ignore During Combine</i> collection " +
                            "or add the script <i>T_IgnoreThisDuringModelCombine</i>. This script will automatically be removed afterwards.\n" +
                            "\n<b>Note</b>: be careful with nested prefabs. Preparing a prefab will alter any other prefabs it is nested under.\n" +
                            "Consider first searching references for dependencies (right-click prefab asset and select <i>DH - Select References in Project</i>).\n", 
                new GUIStyle() {wordWrap = true, richText = true, normal = new GUIStyleState() { textColor = Color.white}});
            DrawUILine(Color.gray, 1);

            if (ResourcePreparer.HasValidTarget)
            {
                var targetObj = ResourcePreparer.Child0.gameObject;

                if (targetObj != ResourcePreparer.TargetObject)
                {
                    ResourcePreparer.UpdateTargetObject(targetObj);
                }
                
                //undo/redo/apply
                if (ResourcePreparer.LastPreparedInstance != null &&
                    ResourcePreparer.LastPreparedInstance == targetObj)
                {
                    if (!ResourcePreparer.AppliedChanges)
                    {
                        if (GUILayout.Button("Apply Changes to Prefab"))
                        {
                            ResourcePreparer.ApplyChangesToPrefab();
                        }
                    
                        if (GUILayout.Button("Revert Changes to Instance"))
                        {
                            ResourcePreparer.RevertChangesToPrefab();
                        }
                    }
                }
                else
                {
                    if (ResourcePreparer.PrefabGroups.Any())
                    {
                        var sb = new StringBuilder();
                        var count = 1;

                        foreach (var prefabGroup in ResourcePreparer.PrefabGroups)
                        {
                            if (!ResourcePreparer.IndexedChildren.TryGetValue(prefabGroup.Key, out var transObjName))
                                continue;
                            sb.Append($"{count}. {transObjName}\n");
                            count++;
                        }

                        GUILayout.Label(
                            $"WARNING: {targetObj.name} contains nested prefabs:\n{sb}" +
                            "Preparing a resource may alter its nested prefabs. " +
                            "Consider unpacking nested prefabs before preparing to avoid conflicts with nested prefab modifications.\n",
                            new GUIStyle()
                            {
                                wordWrap = true,
                                normal = new GUIStyleState() { textColor = new Color(255 / 255f, 140 / 255f, 0) }
                            });
                        DrawUILine(Color.gray, 1);
                    }

                    if (ResourcePreparer.BillboardingRenderers.Any())
                    {
                        GUILayout.Label(
                            $"INFO: {targetObj.name} contains renderers with billboarding materials. These models cannot be properly combined and will be ignored during model combination",
                            new GUIStyle()
                            {
                                wordWrap = true,
                                normal = new GUIStyleState() { textColor = new Color(0, 140 / 255f, 255 / 255f) }
                            });
                        DrawUILine(Color.gray, 1);
                    }
                    
                    ResourcePreparer.DestroyObjects = EditorGUILayout.Toggle("Destroy Objects that are Combined",
                            ResourcePreparer.DestroyObjects);

                    if (GUILayout.Button("Prepare Resource"))
                    {
                        ResourcePreparer.PrepareGameResource();
                    }

                    DrawUILine(Color.gray, 1);

                    //STATS
                    GUILayout.Label("<b>Prefab Stats</b>",
                        new GUIStyle()
                        {
                            richText = true,
                            normal = new GUIStyleState(){textColor = Color.white}
                        });
                    GUILayout.Label($"Total Vert Count: {ResourcePreparer.TotalVertCount}");
                    GUILayout.Label($"Total Sub Mesh Count: {ResourcePreparer.TotalSubMeshCount}");
                    GUILayout.Label($"Material Count: {ResourcePreparer.UniqueMaterials.Count}");

                    var displayedType = ResourcePreparer.SelectedPrefabTypeCode;
                    
                    ResourcePreparer.SelectedPrefabTypeCode =
                        (T_PrefabTypeCode)EditorGUILayout.EnumPopup("Prefab Type:",
                            ResourcePreparer.SelectedPrefabTypeCode);

                    if (displayedType != ResourcePreparer.SelectedPrefabTypeCode)
                    {
                        ResourcePreparer.FrequencyScore =
                            T_ResourcePreparerUtilities.GetFrequencyScoreForPrefabType(ResourcePreparer
                                .SelectedPrefabTypeCode);
                    }

                    ResourcePreparer.FrequencyScore = EditorGUILayout.Slider(new GUIContent("Frequency Score")
                        {
                            tooltip = "How often an instance might appear in a scene compared to a hex column."
                        },
                        ResourcePreparer.FrequencyScore, .01f, 10f);
                    
                    
                    var subMeshCount = math.max(ResourcePreparer.TotalSubMeshCount, 1);
                    var avgMeshVertCount = ResourcePreparer.TotalVertCount / subMeshCount;
                    
                    var rawScore = 
                        ResourcePreparer.TotalSubMeshCount * avgMeshVertCount * ResourcePreparer.FrequencyScore + 
                        ResourcePreparer.TotalVertCount * ResourcePreparer.FrequencyScore;
                    
                    const float maxRawScore = 25_000;
                    var perfRisk = math.clamp(math.remap(0, maxRawScore, 0, 100, rawScore), 0, 100);

                    var colorLerpF4 = math.lerp(new float4(0, 1, 0, 1), new float4(1, 0, 0, 1), perfRisk / 100f);
                    var colorLerp = new Color(colorLerpF4.x, colorLerpF4.y, colorLerpF4.z, colorLerpF4.w);
                    
                    GUILayout.Label($"Performance Risk (0-100): {perfRisk:F2}",
                        new GUIStyle()
                        {
                            wordWrap = true,
                            normal = new GUIStyleState() { textColor = colorLerp}
                        });

                    if (GUILayout.Button("Refresh Stats"))
                    {
                        ResourcePreparer.RefreshModelStats();
                    }
                }
            }
            else
            {
                ResetInstances();
                var msg = $"Missing target: Please drag in a prefab as a child of {ResourcePreparer.Container.name}.";
                if (!ResourcePreparer.ValidTargetCount)
                {
                    //set above
                }
                else if (!ResourcePreparer.TargetIsPrefab)
                {
                    msg = $"Invalid target: {ResourcePreparer.Child0.name} is not a prefab.";
                }

                GUILayout.Label(msg,
                    new GUIStyle()
                    {
                        wordWrap = true, 
                        normal = new GUIStyleState() { textColor = new Color(255/255f, 15/255f, 15/255f) }
                    });
            }
        }

        private void ResetInstances()
        {
            ResourcePreparer.Reset();
        }
        
        private void DrawUILine(Color color, int thickness = 2, int padding = 10) {
            Rect r = EditorGUILayout.GetControlRect(GUILayout.Height(padding + thickness));
            r.height = thickness;
            r.y += padding / 2f;
            r.x -= 2;
            EditorGUI.DrawRect(r, color);
        }
    }
}
