using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.WorldGeneration_4_0
{
    [CustomPropertyDrawer(typeof(HexCoordinates))]
    public class HexCoordinatesDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(rect, label, property);

            var offsetXProperty = property.FindPropertyRelative("_offset.X");
            var offsetZProperty = property.FindPropertyRelative("_offset.Z");

            float oldWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 20;

            OffsetCoordinates offset = new OffsetCoordinates(offsetXProperty.intValue, offsetZProperty.intValue, 0);
            HexCoordinates coords = new HexCoordinates(offset);

            float labelArea = rect.width * 0.8f;

            int coordsX = coords.X;
            int coordsZ = coords.Z;

            int hexX = EditorGUI.IntField(new Rect(rect.x, rect.y, labelArea / 2, EditorGUIUtility.singleLineHeight), "X", coordsX);
            int hexZ = EditorGUI.IntField(new Rect(rect.x + labelArea / 2, rect.y, labelArea / 2, EditorGUIUtility.singleLineHeight), "Z", coordsZ);

            OffsetCoordinates result = (new HexCoordinates(hexX, hexZ, 0)).ToOffsetCoordinates();
            offsetXProperty.intValue = result.X;
            offsetZProperty.intValue = result.Z;

            EditorGUIUtility.labelWidth = oldWidth;

            EditorGUI.EndProperty();
        }
    }
}