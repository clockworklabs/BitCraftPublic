using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Multiplatform
{
    [CustomPropertyDrawer(typeof(PlatformTargetAttribute))]
    public class PlatformTargetDrawer : PropertyDrawer
    {
        private bool Foldout { get; set; }

        private static string[] names;
        private static string[] Names
        {
            get
            {
                if (names == null)
                {
                    names = Platform.Values.Select(target => target.Name).ToArray();
                }

                return names;
            }
        }

        private static int count = -1;
        private static int Count
        {
            get
            {
                if (count <= 0)
                {
                    count = Names.Length;
                }

                return count;
            }
        }

        private static int[] values;
        private static int[] Values
        {
            get
            {
                if (values == null)
                {
                    values = Platform.Values.Select(target => target.Value).ToArray();
                }

                return values;
            }
        }

        private static string[] groupsNames;
        private static string[] GroupsNames
        {
            get
            {
                if (groupsNames == null)
                {
                    groupsNames = PlatformGroup.Values.Select(group => group.Name).ToArray();
                }

                return groupsNames;
            }
        }

        private static int groupsCount = -1;
        private static int GroupsCount
        {
            get
            {
                if (groupsCount <= 0)
                {
                    groupsCount = GroupsNames.Length;
                }

                return groupsCount;
            }
        }

        private static int[] groupsValues;
        private static int[] GroupsValues
        {
            get
            {
                if (groupsValues == null)
                {
                    groupsValues = PlatformGroup.Values.Select(group => group.Value).ToArray();
                }

                return groupsValues;
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var elementsCount = Foldout ? Count + GroupsCount + 1 : 1;

            return EditorGUIUtility.singleLineHeight * elementsCount;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.Integer)
            {
                EditorGUI.LabelField(position, "Use PlatformTarget with int.");
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            var initialValue = property.intValue;
            var value = initialValue;

            var description = GetDescription(value);
            if (!string.IsNullOrEmpty(description))
            {
                label.text += $": {description}";
            }

            Foldout = EditorGUI.Foldout(
                new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight), Foldout, label,
                true);

            if (Foldout)
            {
                var index = 0;
                for (var i = 0; i < GroupsCount; i++)
                {
                    var group = GroupsValues[i];

                    var groupToggle = EditorGUI.ToggleLeft(GetRect(position, index, false), GroupsNames[i],
                                                           IsGroupSet(value, group));
                    index++;

                    if (groupToggle != IsGroupSet(value, group))
                    {
                        if (groupToggle)
                        {
                            value |= group;
                        }
                        else
                        {
                            value &= ~group;
                        }
                    }

                    for (var j = 0; j < Count; j++)
                    {
                        var platform = Values[j];
                        if (IsPartOfGroup(platform, group))
                        {
                            var platformToggle = EditorGUI.ToggleLeft(GetRect(position, index, true), Names[j],
                                                                      IsPlatformSet(value, platform));
                            index++;

                            if (platformToggle)
                            {
                                value |= platform;
                            }
                            else
                            {
                                value &= ~platform;
                            }
                        }
                    }
                }
            }

            if (value != initialValue)
            {
                property.intValue = value;
            }

            EditorGUI.EndProperty();
        }

        private bool IsGroupSet(int value, int group)
        {
            return (value & group) == group;
        }

        private bool IsPlatformSet(int value, int platform)
        {
            return (value & platform) > 0;
        }

        private bool IsPartOfGroup(int platform, int group)
        {
            return (group & platform) > 0;
        }

        private Rect GetRect(Rect position, int index, bool indent)
        {
            return new Rect(indent ? position.x + EditorGUIUtility.singleLineHeight : position.x,
                            position.y + EditorGUIUtility.singleLineHeight * (1 + index),
                            indent ? position.width - EditorGUIUtility.singleLineHeight : position.width,
                            EditorGUIUtility.singleLineHeight);
        }

        private string GetDescription(int value)
        {
            var builder = new StringBuilder();

            for (var i = 0; i < GroupsCount; i++)
            {
                var group = GroupsValues[i];
                var groupSet = IsGroupSet(value, group);
                if (groupSet)
                {
                    builder.Append(builder.Length == 0 ? $"{GroupsNames[i]}" : $", {GroupsNames[i]}");
                    continue;
                }

                for (var j = 0; j < Count; j++)
                {
                    var platform = Values[j];
                    if (!IsPartOfGroup(platform, group))
                    {
                        continue;
                    }

                    var platformSet = IsPlatformSet(value, platform);
                    if (platformSet)
                    {
                        builder.Append(builder.Length == 0 ? $"{Names[j]}" : $", {Names[j]}");
                    }
                }
            }

            return builder.ToString();
        }
    }
}