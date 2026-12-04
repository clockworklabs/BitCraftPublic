using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    [CustomPropertyDrawer(typeof(Seed))]
    public class SeedDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);

            var indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            var fixedPosition = new Rect(position.x, position.y, position.height, position.height);
            var fixedProperty = property.FindPropertyRelative("_fixed");
            EditorGUI.PropertyField(fixedPosition, fixedProperty, GUIContent.none);

            var valuePosition = new Rect(position.x + position.height, position.y, position.width - position.height - 43, position.height);
            var valueProperty = property.FindPropertyRelative("_value");
            EditorGUI.BeginDisabledGroup(fixedProperty.boolValue);
            EditorGUI.PropertyField(valuePosition, valueProperty, GUIContent.none);

            var buttonPosition = new Rect(position.x + position.width - 40, position.y, 40, position.height);
            if (GUI.Button(buttonPosition, "New"))
            {
                valueProperty.intValue = Random.Range(-10000000, 10000000);
            }
            EditorGUI.EndDisabledGroup();

            EditorGUI.indentLevel = indent;

            EditorGUI.EndProperty();
        }
    }
}