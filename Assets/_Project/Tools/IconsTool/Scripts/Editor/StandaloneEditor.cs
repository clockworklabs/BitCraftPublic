using UnityEditor;
using UnityEngine;

namespace BitCraft.IconsTool
{
    public class StandaloneEditor : EditorWindow
    {
        private Editor _editor;

        [MenuItem("BitCraft/Icons Generator")]
        private static void ShowWindow()
        {
            var window = GetWindow<StandaloneEditor>();
            window.titleContent = new GUIContent("Icons Generator");
            window.Show();
        }

        private void OnEnable()
        {
            var generator = FindObjectOfType<Generator>();
            Editor.CreateCachedEditor(generator, typeof(GeneratorEditor), ref _editor);
        }

        private void OnDisable()
        {
            DestroyImmediate(_editor);
        }

        private void OnGUI()
        {
            if (_editor == null)
            {
                return;
            }

            _editor.OnInspectorGUI();
        }
    }
}