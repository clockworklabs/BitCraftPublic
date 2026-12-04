using BitCraft.Spacetime;
using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    [CustomEditor(typeof(CameraPlacement))]
    public class CameraPlacementInspector : Editor
    {
        private SerializedProperty zoomProperty;
        private SerializedProperty horizontalAngleProperty;
        private SerializedProperty verticalAngleProperty;

        private float MinZoom { get; set; }
        private float MaxZoom { get; set; }
        private float MinAngle { get; set; }
        private float MaxAngle { get; set; }

        private void OnEnable()
        {
            zoomProperty = serializedObject.FindProperty("_zoom");
            horizontalAngleProperty = serializedObject.FindProperty("_horizontalAngle");
            verticalAngleProperty = serializedObject.FindProperty("_verticalAngle");

            if (Application.isPlaying)
            {
                var dimensionInstance = InteriorInstanceDesc.Get(Dimensions.CurrentDimension.InteriorInstanceId);
                if (dimensionInstance != null)
                {
                    MinZoom = dimensionInstance.MinZoom;
                    MaxZoom = dimensionInstance.MaxZoom;
                    MinAngle = dimensionInstance.MinAngle;
                    MaxAngle = dimensionInstance.MaxAngle;
                }
            }
        }

        public override void OnInspectorGUI()
        {
            if (serializedObject.isEditingMultipleObjects)
            {
                GUILayout.Label("Multi object edition is not supported.");
                return;
            }

            var currentTarget = target;
            var go = currentTarget switch
            {
                Component component => component.gameObject,
                GameObject gameObject => gameObject,
                _ => null
            };

            var isPrefab = PrefabUtility.IsPartOfPrefabAsset(go);
            if (!isPrefab)
            {
                GUILayout.Label("You must edit the prefab.");
                return;
            }

            serializedObject.Update();

            if (Application.isPlaying)
            {
                var cameraController = MainSceneController.Shared.CameraController;
                if (cameraController != null)
                {
                    GUILayout.Label("Current Values", EditorStyles.boldLabel);

                    GUI.enabled = false;

                    EditorGUILayout.Slider("Zoom", cameraController.WorldZoom, MinZoom, MaxZoom);
                    EditorGUILayout.FloatField("Horizontal Angle", cameraController.WorldHorizontalAngle);
                    EditorGUILayout.Slider("Vertical Angle", cameraController.WorldVerticalAngle, MinAngle, MaxAngle);

                    GUI.enabled = true;

                    GUILayout.Label("Target Values", EditorStyles.boldLabel);
                }

                zoomProperty.floatValue = EditorGUILayout.Slider("Zoom", zoomProperty.floatValue, MinZoom, MaxZoom);
                horizontalAngleProperty.floatValue = EditorGUILayout.FloatField("Horizontal Angle", horizontalAngleProperty.floatValue);
                verticalAngleProperty.floatValue = EditorGUILayout.Slider("Vertical Angle", verticalAngleProperty.floatValue, MinAngle, MaxAngle);

                if (cameraController != null)
                {
                    var mustForcePosition = serializedObject.hasModifiedProperties;

                    if (GUILayout.Button("Copy current values"))
                    {
                        zoomProperty.floatValue = cameraController.WorldZoom;
                        horizontalAngleProperty.floatValue = cameraController.WorldHorizontalAngle;
                        verticalAngleProperty.floatValue = cameraController.WorldVerticalAngle;
                    }
                    if (GUILayout.Button("Reset camera"))
                    {
                        mustForcePosition = true;
                    }

                    if (mustForcePosition)
                    {
                        cameraController.ForcePosition(zoomProperty.floatValue, horizontalAngleProperty.floatValue, verticalAngleProperty.floatValue);
                    }
                }
            }
            else
            {
                EditorGUILayout.PropertyField(zoomProperty);
                EditorGUILayout.PropertyField(horizontalAngleProperty);
                EditorGUILayout.PropertyField(verticalAngleProperty);
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}