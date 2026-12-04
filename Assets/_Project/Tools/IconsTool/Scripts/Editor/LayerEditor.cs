using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BitCraft.IconsTool
{
    [CustomEditor(typeof(Layer))]
    public class LayerEditor : Editor
    {
        private Template[] _templates;
        private Template[] Templates => _templates ??= FindObjectsByType<Template>(FindObjectsSortMode.InstanceID);

        private SerializedProperty FolderProperty { get; set; }
        private SerializedProperty TemplateProperty { get; set; }

        private LayerTreeView TreeView { get; set; }

        internal Object SelectedObject { get; private set; }

        private Editor _selectedEditor;

        private readonly LayerVisibility _visibility = new();

        private Texture2D PlusIcon { get; set; }
        private Texture2D MinusIcon { get; set; }

        private GenericMenu Menu { get; set; }

        private bool? _autoSelect;
        private bool AutoSelect
        {
            get
            {
                if (!_autoSelect.HasValue)
                {
                    _autoSelect = EditorPrefs.GetBool("IconsGeneratorAutoSelect", false);
                }

                return _autoSelect.Value;
            }
            set
            {
                if (_autoSelect.HasValue && _autoSelect.Value == value)
                {
                    return;
                }

                _autoSelect = value;
                EditorPrefs.SetBool("IconsGeneratorAutoSelect", value);
            }
        }

        private void OnEnable()
        {
            FolderProperty = serializedObject.FindProperty("_folder");
            TemplateProperty = serializedObject.FindProperty("_template");

            var layersIcon = EditorGUIUtility.IconContent("FindByType").image as Texture2D;
            var iconsIcon = EditorGUIUtility.IconContent("d_RawImage Icon").image as Texture2D;
            PlusIcon = EditorGUIUtility.IconContent("Toolbar Plus").image as Texture2D;
            MinusIcon = EditorGUIUtility.IconContent("Toolbar Minus").image as Texture2D;

            TreeView = new LayerTreeView(target as Layer, layersIcon, iconsIcon, new TreeViewState());
            TreeView.OnSelection += TreeSelectionChanged;

            Menu = new GenericMenu();
            Menu.AddItem(new GUIContent("Add Layer"), false, AddLayer);
            Menu.AddItem(new GUIContent("Add Icon"), false, AddIcon);
        }

        private void OnDisable()
        {
            _visibility.Dispose();

            DestroyImmediate(_selectedEditor);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            if ((serializedObject.targetObject as Layer)?.Parent != null)
            {
                EditorGUILayout.PropertyField(FolderProperty);

                GUILayout.BeginHorizontal();
                GUILayout.Label("Template");
                var currentTemplate = TemplateProperty.objectReferenceValue;
                foreach (var template in Templates)
                {
                    if (GUILayout.Toggle(currentTemplate == template, template.name, "Button"))
                    {
                        TemplateProperty.objectReferenceValue = template;
                    }
                }
                GUILayout.EndHorizontal();
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            TreeView?.OnGUI(GUILayoutUtility.GetRect(0, 100000, 0, TreeView.totalHeight));
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginHorizontal();
            AutoSelect = GUILayout.Toggle(AutoSelect, "Auto Select", GUI.skin.button);
            if (SelectedObject != null)
            {
                if (GUILayout.Button("Deselect"))
                {
                    TreeView?.Deselect();
                }
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(PlusIcon))
            {
                Menu.ShowAsContext();
            }
            if (SelectedObject != null)
            {
                if (GUILayout.Button(MinusIcon))
                {
                    RemoveSelected();
                }
            }
            EditorGUILayout.EndHorizontal();
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();

            if (SelectedObject == null)
            {
                return;
            }

            var isLayer = SelectedObject is Layer;
            var selectedGameObject = ((MonoBehaviour)SelectedObject).gameObject;

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(isLayer ? "Layer" : "Icon", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Select"))
            {
                Selection.objects = new Object[] { selectedGameObject };
            }

            EditorGUILayout.EndHorizontal();
            selectedGameObject.name = EditorGUILayout.TextField("Name", selectedGameObject.name);

            if (isLayer)
            {
                CreateCachedEditor(SelectedObject, typeof(LayerDetailsEditor), ref _selectedEditor);
                _selectedEditor.OnInspectorGUI();
            }
        }

        private void TreeSelectionChanged(Object obj)
        {
            SelectedObject = obj;
            _visibility.ShowSelection(target as Layer, obj as Component);
            if (SelectedObject == null || !AutoSelect)
            {
                return;
            }

            var selectedGameObject = ((Component)obj).gameObject;
            Selection.objects = new Object[] { selectedGameObject };
        }

        private void AddLayer()
        {
            var serializedObject = SelectedObject != null ? new SerializedObject(SelectedObject) : this.serializedObject;
            if (SelectedObject is Icon)
            {
                var layerProperty = serializedObject.FindProperty("_layer");
                serializedObject = new SerializedObject(layerProperty.objectReferenceValue);
            }

            var targetObject = serializedObject.targetObject;
            if (targetObject == null)
            {
                return;
            }

            var targetTransform = ((MonoBehaviour)targetObject).transform;

            var layersProperty = serializedObject.FindProperty("_layers");
            var index = layersProperty.arraySize;

            var gameObject = new GameObject($"Layer {index}", typeof(Layer));
            gameObject.transform.SetParent(targetTransform);
            var layer = gameObject.GetComponent<Layer>();

            serializedObject.Update();
            layersProperty.InsertArrayElementAtIndex(index);
            layersProperty.GetArrayElementAtIndex(index).objectReferenceValue = layer;
            serializedObject.ApplyModifiedProperties();

            var layerSerializedObject = new SerializedObject(layer);
            layerSerializedObject.Update();
            layerSerializedObject.FindProperty("_parent").objectReferenceValue = targetObject;
            layerSerializedObject.ApplyModifiedProperties();

            TreeView?.Reload();
            _visibility.ShowSelection(target as Layer, SelectedObject as Component);
        }

        private void AddIcon()
        {
            var serializedObject = SelectedObject != null ? new SerializedObject(SelectedObject) : this.serializedObject;
            if (SelectedObject is Icon)
            {
                var layerProperty = serializedObject.FindProperty("_layer");
                serializedObject = new SerializedObject(layerProperty.objectReferenceValue);
            }

            var targetObject = serializedObject.targetObject;
            if (targetObject == null)
            {
                return;
            }

            var targetTransform = ((MonoBehaviour)targetObject).transform;

            var iconsProperty = serializedObject.FindProperty("_icons");
            var index = iconsProperty.arraySize;

            var gameObject = new GameObject($"Icon {index}", typeof(Icon));
            gameObject.transform.SetParent(targetTransform);
            var icon = gameObject.GetComponent<Icon>();

            serializedObject.Update();
            iconsProperty.InsertArrayElementAtIndex(index);
            iconsProperty.GetArrayElementAtIndex(index).objectReferenceValue = icon;
            serializedObject.ApplyModifiedProperties();

            var iconSerializedObject = new SerializedObject(icon);
            iconSerializedObject.Update();
            iconSerializedObject.FindProperty("_layer").objectReferenceValue = targetObject;
            iconSerializedObject.ApplyModifiedProperties();

            TreeView?.Reload();
            _visibility.ShowSelection(target as Layer, SelectedObject as Component);
        }

        private void RemoveSelected()
        {
            if (SelectedObject == null)
            {
                return;
            }

            var serializedObject = new SerializedObject(SelectedObject);
            switch (SelectedObject)
            {
                case Layer _:
                    var parentProperty = serializedObject.FindProperty("_parent");
                    serializedObject = new SerializedObject(parentProperty.objectReferenceValue);
                    break;
                case Icon _:
                    var layerProperty = serializedObject.FindProperty("_layer");
                    serializedObject = new SerializedObject(layerProperty.objectReferenceValue);
                    break;
            }

            var targetObject = serializedObject.targetObject;
            if (targetObject == null)
            {
                return;
            }

            var index = -1;
            SerializedProperty property;
            switch (SelectedObject)
            {
                case Layer _:
                    property = serializedObject.FindProperty("_layers");
                    break;
                case Icon _:
                    property = serializedObject.FindProperty("_icons");
                    break;
                default:
                    return;
            }
            for (int i = 0, n = property.arraySize; i < n; i++)
            {
                if (property.GetArrayElementAtIndex(i).objectReferenceValue != SelectedObject)
                {
                    continue;
                }

                index = i;
                break;
            }

            if (index < 0)
            {
                return;
            }

            serializedObject.Update();
            property.DeleteArrayElementAtIndex(index);
            serializedObject.ApplyModifiedProperties();

            var selectedGameObject = ((MonoBehaviour)SelectedObject).gameObject;
            TreeView?.Deselect();
            DestroyImmediate(selectedGameObject);

            TreeView?.Reload();
        }
    }
}
