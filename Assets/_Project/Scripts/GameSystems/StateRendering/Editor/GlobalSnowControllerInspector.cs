using UnityEditor;
using UnityEngine;

namespace BitCraft.WeatherAuthoring
{
    [CustomPropertyDrawer(typeof(DeployableSnowTrackProfile))]
    public sealed class DeployableSnowTrackProfileDrawer : PropertyDrawer
    {
        private static readonly string[] Common = { "name", "modelAddress", "enabled", "wheelTracks", "lifetime", "strength", "groundTolerance", "contacts" };
        private static readonly string[] Animal = { "stepDistance", "footprintSize" };
        private static readonly string[] Vehicle = { "wheelWidth", "driverFootprints", "driverFootprintOffset" };

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var height = EditorGUIUtility.singleLineHeight;
            if (!property.isExpanded) return height;
            foreach (var name in Common) height += EditorGUI.GetPropertyHeight(property.FindPropertyRelative(name), true) + EditorGUIUtility.standardVerticalSpacing;
            foreach (var name in property.FindPropertyRelative("wheelTracks").boolValue ? Vehicle : Animal)
                height += EditorGUI.GetPropertyHeight(property.FindPropertyRelative(name), true) + EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var title = property.FindPropertyRelative("name").stringValue;
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, string.IsNullOrEmpty(title) ? label.text : title, true);
            if (property.isExpanded)
            {
                EditorGUI.indentLevel++;
                var y = position.y + EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
                void Field(string name)
                {
                    var child = property.FindPropertyRelative(name);
                    var height = EditorGUI.GetPropertyHeight(child, true);
                    EditorGUI.PropertyField(new Rect(position.x,y,position.width,height),child,true);
                    y += height + EditorGUIUtility.standardVerticalSpacing;
                }
                foreach (var name in Common) Field(name);
                foreach (var name in property.FindPropertyRelative("wheelTracks").boolValue ? Vehicle : Animal) Field(name);
                EditorGUI.indentLevel--;
            }
            EditorGUI.EndProperty();
        }
    }

    [CustomEditor(typeof(GlobalSnowController))]
    public sealed class GlobalSnowControllerInspector : UnityEditor.Editor
    {
        private const string DefaultsPath = "Assets/_Project/Resources/GlobalSnow.prefab";
        private string saveStatus;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
            var stage = serializedObject.FindProperty("winterStage");
            EditorGUILayout.PropertyField(stage);
            var name = stage.enumValueIndex == 0 ? "earlySnow" : stage.enumValueIndex == 1 ? "settlingSnow" : "fullWinter";
            var settings = serializedObject.FindProperty(name);
            settings.isExpanded = true;
            EditorGUILayout.PropertyField(settings, new GUIContent("Selected stage settings"), true);
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("deployableFootprints"), new GUIContent("Deployable footprints and wheel tracks"), true);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Shared references", EditorStyles.boldLabel);
            foreach (var property in new[] { "worldCamera", "followTarget", "flakeMaterial", "geometrySnowMaterial" })
                EditorGUILayout.PropertyField(serializedObject.FindProperty(property));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("resourceExclusionDistance"));
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("geometrySnow"), new GUIContent("Geometry snow (Enhanced at runtime)"));
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Each stage keeps its own settings. Save all three stages and the selected default to GlobalSnow.prefab, including tweaks made in Play mode.", MessageType.Info);
            if (GUILayout.Button("Save settings as default", GUILayout.Height(30))) SaveDefaults((GlobalSnowController)target);
            if (GUILayout.Button("Save footprint settings as default", GUILayout.Height(26))) SaveDefaults((GlobalSnowController)target, true);
            if (!string.IsNullOrEmpty(saveStatus)) EditorGUILayout.HelpBox(saveStatus, MessageType.Info);
        }

        private void SaveDefaults(GlobalSnowController source, bool footprintsOnly = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultsPath);
            var defaults = prefab != null ? prefab.GetComponent<GlobalSnowController>() : null;
            if (defaults == null)
            {
                saveStatus = "Could not find the GlobalSnow prefab.";
                Debug.LogError(saveStatus);
                return;
            }
            // Copy only authored settings. Runtime particles, cameras and player transforms
            // must never become references in the startup prefab.
            Undo.RecordObject(defaults, "Save seasonal weather defaults");
            if (footprintsOnly)
            {
                CopyCharacterFootprints(source.earlySnow, defaults.earlySnow);
                CopyCharacterFootprints(source.settlingSnow, defaults.settlingSnow);
                CopyCharacterFootprints(source.fullWinter, defaults.fullWinter);
            }
            else
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source.earlySnow), defaults.earlySnow);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source.settlingSnow), defaults.settlingSnow);
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source.fullWinter), defaults.fullWinter);
                defaults.winterStage = source.winterStage;
            }
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source.deployableFootprints), defaults.deployableFootprints);
            if (!footprintsOnly)
            {
                defaults.geometrySnow = false; // Standard remains the default quality.
                defaults.resourceExclusionDistance = source.resourceExclusionDistance;
                if (source.flakeMaterial != null && EditorUtility.IsPersistent(source.flakeMaterial)) defaults.flakeMaterial = source.flakeMaterial;
                if (source.geometrySnowMaterial != null && EditorUtility.IsPersistent(source.geometrySnowMaterial)) defaults.geometrySnowMaterial = source.geometrySnowMaterial;
            }
            EditorUtility.SetDirty(defaults);
            PrefabUtility.SavePrefabAsset(prefab, out var success);
            saveStatus = success ? (footprintsOnly ? "Saved character footprints and all deployable track profiles." : "Saved all stage settings, deployable tracks and the selected default.") : "Saving the GlobalSnow prefab failed. See the Console.";
            if (success) Debug.Log(saveStatus, prefab);
            else Debug.LogError(saveStatus, prefab);
        }

        private static void CopyCharacterFootprints(GlobalSnowController.WinterPreset source, GlobalSnowController.WinterPreset destination)
        {
            destination.leaveFootprints = source.leaveFootprints;
            destination.footprintStepDistance = source.footprintStepDistance;
            destination.footprintLifetime = source.footprintLifetime;
            destination.footprintStrength = source.footprintStrength;
            destination.footprintSize = source.footprintSize;
            destination.footprintFootSeparation = source.footprintFootSeparation;
            destination.footprintGroundTolerance = source.footprintGroundTolerance;
        }
    }
}
