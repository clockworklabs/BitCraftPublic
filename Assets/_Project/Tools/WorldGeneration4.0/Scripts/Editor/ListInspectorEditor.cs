using System;
using Malee.List;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public class ListInspectorEditor
    {
        public event Action<SerializedProperty> OnSelection;
        public event Action<SerializedProperty> OnNewElement;
        public event Action<SerializedProperty> OnRemoveElement;

        private SerializedProperty Property { get; }
        private ReorderableList List { get; }

        public int Count => List.Length;
        public int SelectedIndex => List.Index;
        public SerializedProperty Selected => SelectedIndex >= 0 ? Property.GetArrayElementAtIndex(SelectedIndex) : null;

        private bool Dirty { get; set; }

        public ListInspectorEditor(SerializedProperty property)
        {
            Property = property;
            List = new ReorderableList(Property);
            List.onReorderCallback += OnReorder;
            List.onSelectCallback += OnSelect;
            List.onAddCallback += OnAdd;
            List.onRemoveCallback += OnRemove;
        }

        public bool OnInspectorGUI()
        {
            Property.serializedObject.Update();

            List.DoLayoutList();

            var dirty = Property.serializedObject.ApplyModifiedProperties();
            dirty |= Dirty;

            Dirty = false;

            return dirty;
        }

        public void Deselect() => List.Index = -1;

        private void OnReorder(ReorderableList list) => Dirty = true;

        private void OnSelect(ReorderableList list)
        {
            Dirty = true;

            OnSelection?.Invoke(Property.GetArrayElementAtIndex(list.Index));
        }
        private void OnAdd(ReorderableList list)
        {
            Property.serializedObject.Update();
            var property = List.AddItem();
            Property.serializedObject.ApplyModifiedProperties();

            Dirty = true;

            OnNewElement?.Invoke(property);
        }
        private void OnRemove(ReorderableList list)
        {
            if (SelectedIndex < 0 || SelectedIndex >= List.Length)
            {
                return;
            }

            var index = SelectedIndex;

            var property = Property.GetArrayElementAtIndex(SelectedIndex);
            OnRemoveElement?.Invoke(property);

            Property.serializedObject.Update();
            List.RemoveItem(index);
            Property.serializedObject.ApplyModifiedProperties();

            Dirty = true;
        }
    }
}