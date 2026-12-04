using BitCraft.Tools;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.HexTerrainTools
{
    [CustomEditor(typeof(HexTerrainEntityData))]
    public class HexTerrainEntityDataEditor : Editor
    {
        private SerializedProperty EntitiesProperty { get; set; }

        private HexTerrainEntityData Data => target as HexTerrainEntityData;

        private int _selectedIndex = -1;
        private int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (_selectedIndex == value)
                {
                    return;
                }

                _selectedIndex = value;

                SelectedProperty = _selectedIndex >= 0 ? EntitiesProperty.GetArrayElementAtIndex(_selectedIndex) : null;
            }
        }

        private SerializedProperty _selectedProperty;
        private SerializedProperty SelectedProperty
        {
            get => _selectedProperty;
            set
            {
                if (_selectedProperty == value)
                {
                    return;
                }

                _selectedProperty = value;

                if (_selectedProperty == null)
                {
                    return;
                }

                SelectedBrushSizeProperty = _selectedProperty.FindPropertyRelative("brushSize");
                SelectedBrushSmoothnessProperty = _selectedProperty.FindPropertyRelative("brushSmoothness");
                SelectedBrushDensityProperty = _selectedProperty.FindPropertyRelative("brushDensity");
                SelectedCenterOnlyProperty = _selectedProperty.FindPropertyRelative("centerOnly");
                SelectedRandomRotationProperty = _selectedProperty.FindPropertyRelative("randomRotation");
                SelectedRandomScaleProperty = _selectedProperty.FindPropertyRelative("randomScale");
                SelectedRandomXZScaleProperty = _selectedProperty.FindPropertyRelative("randomXZScale");
                SelectedRandomYScaleProperty = _selectedProperty.FindPropertyRelative("randomYScale");
            }
        }

        private SerializedProperty SelectedBrushSizeProperty { get; set; }
        private SerializedProperty SelectedBrushSmoothnessProperty { get; set; }
        private SerializedProperty SelectedBrushDensityProperty { get; set; }
        private SerializedProperty SelectedCenterOnlyProperty { get; set; }
        private SerializedProperty SelectedRandomRotationProperty { get; set; }
        private SerializedProperty SelectedRandomScaleProperty { get; set; }
        private SerializedProperty SelectedRandomXZScaleProperty { get; set; }
        private SerializedProperty SelectedRandomYScaleProperty { get; set; }

        private bool UpdatedPrefab { get; set; }

        private void OnEnable()
        {
            EntitiesProperty = serializedObject.FindProperty("_entities");
        }

        public bool OnInspectorGUI(bool editSelected, out int selectedBrushSize)
        {
            var dirty = false;

            serializedObject.Update();
            var entitiesCount = EntitiesProperty.arraySize;
            var contents = new GUIContent[entitiesCount];
            for (var i = 0; i < entitiesCount; i++)
            {
                contents[i] = new GUIContent();
                var element = EntitiesProperty.GetArrayElementAtIndex(i);
                var prefab = element.FindPropertyRelative("prefab").objectReferenceValue as GameObject;
                if (prefab != null)
                {
                    contents[i].text = prefab.name;
                    contents[i].tooltip = name;

                    var texture = AssetPreview.GetAssetPreview(prefab);
                    contents[i].image = texture;
                }
                else
                {
                    contents[i].text = "Missing";
                }
            }

            GUILayout.Label("Entities", EditorStyles.boldLabel);
            SelectedIndex = AspectSelectionGridImageAndText(SelectedIndex, contents, 64, "GridListText", "No entities defined", out var doubleClick);
            if (doubleClick)
            {
                HexTerrainEntityCreatorWizard.CreateWizard(prefab =>
                {
                    Undo.RecordObject(target, "Update entity prefab");
                    Data.UpdateEntityPrefab(SelectedIndex, prefab);
                    EditorUtility.SetDirty(target);

                    UpdatedPrefab = true;
                });
            }

            var t = new GUIContent("Edit entities", EditorGUIUtility.IconContent("SettingsIcon").image, "Add/remove entity definitions");
            var choices = SelectedIndex >= 0 ? new[] { "Add Entity", "Remove Entity", "Update Prefab" } : new[] { "Add Entity" };

            var command = EditorGUILayout.Popup(t, -1, choices);

            switch (command)
            {
                case 0:
                    {
                        Undo.RecordObject(target, "Add entity type");
                        HexTerrainEntityCreatorWizard.CreateWizard(Data.AddEntity);
                        EditorUtility.SetDirty(target);
                        break;
                    }
                case 1:
                    {
                        Undo.RecordObject(target, "Remove entity type");
                        Data.RemoveEntity(SelectedIndex);
                        EditorUtility.SetDirty(target);

                        dirty = true;
                        break;
                    }
                case 2:
                    {
                        HexTerrainEntityCreatorWizard.CreateWizard(prefab =>
                        {
                            Undo.RecordObject(target, "Update entity prefab");
                            Data.UpdateEntityPrefab(SelectedIndex, prefab);
                            EditorUtility.SetDirty(target);

                            UpdatedPrefab = true;
                        });

                        break;
                    }
            }

            selectedBrushSize = 0;
            if (SelectedProperty != null)
            {
                if (editSelected)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.PropertyField(SelectedBrushSizeProperty);
                    EditorGUILayout.PropertyField(SelectedBrushSmoothnessProperty);
                    EditorGUILayout.PropertyField(SelectedBrushDensityProperty);
                    EditorGUILayout.PropertyField(SelectedCenterOnlyProperty);
                    EditorGUILayout.PropertyField(SelectedRandomRotationProperty);
                    EditorGUILayout.PropertyField(SelectedRandomScaleProperty);
                    if (SelectedRandomScaleProperty.boolValue)
                    {
                        EditorGUILayout.PropertyField(SelectedRandomXZScaleProperty);
                        EditorGUILayout.PropertyField(SelectedRandomYScaleProperty);
                    }

                    SelectedProperty.serializedObject.ApplyModifiedProperties();
                }

                selectedBrushSize = SelectedBrushSizeProperty.intValue;
            }

            if (UpdatedPrefab)
            {
                dirty = true;
                UpdatedPrefab = false;
            }

            return dirty;
        }

        public void Paint(HexTerrainData terrainData, HexCoordinates center)
        {
            if (SelectedProperty == null)
            {
                return;
            }

            var brushSize = SelectedBrushSizeProperty.intValue;
            var brushSmoothness = SelectedBrushSmoothnessProperty.floatValue;
            var brushDensity = SelectedBrushDensityProperty.floatValue;
            var centerOnly = SelectedCenterOnlyProperty.boolValue;
            var randomRotation = SelectedRandomRotationProperty.boolValue;
            var randomScale = SelectedRandomScaleProperty.boolValue;
            var randomXZScale = randomScale ? SelectedRandomXZScaleProperty.vector2Value : Vector2.one;
            var randomYScale = randomScale ? SelectedRandomYScaleProperty.vector2Value : Vector2.one;

            Paint(terrainData, center, brushSize, brushSmoothness, brushDensity, centerOnly, randomRotation, randomXZScale.x, randomXZScale.y, randomYScale.x, randomYScale.y);
        }

        public void Paint(HexTerrainData terrainData, HexCoordinates center, int brushSize, float brushSmoothness, float brushDensity, bool centerOnly, bool randomRotation, float minXZScale, float maxXZScale, float minYScale, float maxYScale)
        {
            if (SelectedIndex < 0)
            {
                return;
            }
            var selected = EntitiesProperty.GetArrayElementAtIndex(SelectedIndex);
            if (selected == null)
            {
                return;
            }

            var list = ListPool<(HexCoordinates, float)>.Get();
            BrushUtils.WeightedCoordinatesInRadius(list, center, brushSize, brushSmoothness);

            var randomScale = !Mathf.Approximately(minXZScale, maxXZScale) || !Mathf.Approximately(minYScale, maxYScale);

            Undo.RecordObject(target, "Paint entities");
            foreach (var (coords, weight) in list)
            {
                var density = brushDensity * weight;
                if (Data.EntityExists(coords) || (density < 1 && Random.value >= density))
                {
                    continue;
                }

                var (tCoords0, tCoords1, tCoords2) = coords.TerrainCoordinates();
                var e0 = terrainData.GetElevation(tCoords0);
                if (centerOnly)
                {
                    if (!coords.IsCenter())
                    {
                        continue;
                    }
                }
                else
                {
                    var e1 = terrainData.GetElevation(tCoords1);
                    var e2 = terrainData.GetElevation(tCoords2);
                    if (e0 != e1 || e1 != e2)
                    {
                        continue;
                    }
                }

                // skip if under water
                var waterLevel = terrainData.GetWaterLevel(tCoords0);
                if (waterLevel > e0)
                {
                    continue;
                }

                Data.AddInstance(new HexTerrainEntityInstance
                {
                    heightScale = randomScale ? Random.Range(minYScale, maxYScale) : 1,
                    widthScale = randomScale ? Random.Range(minXZScale, maxXZScale) : 1,
                    rotation = randomRotation ? Random.Range(0, 360) : 0f,
                    location = coords,
                    entityIndex = SelectedIndex
                });
            }
            ListPool<(HexCoordinates, float)>.Add(list);

            EditorUtility.SetDirty(target);
        }

        public void Erase(HexCoordinates center, bool all)
        {
            if (SelectedProperty == null)
            {
                return;
            }

            var brushSize = SelectedBrushSizeProperty.intValue;
            var brushSmoothness = SelectedBrushSmoothnessProperty.floatValue;

            Erase(center, brushSize, brushSmoothness, all);
        }

        public void Erase(HexCoordinates center, int brushSize, float brushSmoothness, bool all)
        {
            var list = ListPool<(HexCoordinates, float)>.Get();
            BrushUtils.WeightedCoordinatesInRadius(list, center, brushSize, brushSmoothness);

            Undo.RecordObject(target, "Remove entities");
            foreach (var (coords, weight) in list)
            {
                if (weight < 1 && Random.value >= weight)
                {
                    continue;
                }

                var index = Data.EntityInstances.FindIndex(i => i.location.Equals(coords));
                if (index < 0)
                {
                    continue;
                }
                if (all || Data.EntityInstances[index].entityIndex == SelectedIndex)
                {
                    Data.RemoveInstance(index);
                }
            }
            ListPool<(HexCoordinates, float)>.Add(list);

            EditorUtility.SetDirty(target);
        }

        private static int AspectSelectionGridImageAndText(int selected, GUIContent[] textures, int approxSize, GUIStyle style, string emptyString, out bool doubleClick)
        {
            var retval = -1;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.MinHeight(10));

            doubleClick = false;

            if (textures.Length != 0)
            {
                var rect = GetBrushAspectRect(textures.Length, approxSize, 12, out int xCount);

                var evt = UnityEngine.Event.current;
                if (evt.type == EventType.MouseDown && evt.clickCount == 2 && rect.Contains(evt.mousePosition))
                {
                    doubleClick = true;
                    evt.Use();
                }

                retval = GUI.SelectionGrid(rect, Mathf.Min(selected, textures.Length - 1), textures, xCount, style);
            }
            else
            {
                GUILayout.Label(emptyString);
            }

            GUILayout.EndVertical();

            return retval;
        }

        private static Rect GetBrushAspectRect(int elementCount, int approxSize, int extraLineHeight, out int xCount)
        {
            xCount = Mathf.CeilToInt((EditorGUIUtility.currentViewWidth - 20) / approxSize);
            var yCount = elementCount / xCount;
            if (elementCount % xCount != 0)
            {
                yCount++;
            }

            var r1 = GUILayoutUtility.GetAspectRect(xCount / (float)yCount);
            var r2 = GUILayoutUtility.GetRect(10, extraLineHeight * yCount);
            r1.height += r2.height;
            return r1;
        }
    }
}