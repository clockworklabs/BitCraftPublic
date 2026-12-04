#if ODIN_INSPECTOR
using System.IO;
using BitCraft.VFX;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class BatchActionWindow : OdinEditorWindow
    {
        // TODO: Select button - tries to find existing one at BatchActionScriptPath.
        [SerializeReference, BoxGroup("Run Existing"), InlineProperty, HideLabel, PropertyOrder(1)]
        public BatchAction batchAction;

        private const string BatchActionScriptPath = "Assets/_Project/Scripts/StaticDataSOs/Editor/BatchActions";
        private static readonly string AbsPathToAssets = Path.GetDirectoryName(Application.dataPath);

        public static void Open()
        {
            var window = GetWindow<BatchActionWindow>("Batch Actions");
            window.Show();
        }

        [Button("New", ButtonHeight = 30, Icon = SdfIconType.FileEarmark), PropertyOrder(-1)]
        [HorizontalGroup("Buttons", width: 150)]
        private void New()
        {
            var savePath = EditorUtility.SaveFilePanel("New Script", BatchActionScriptPath, "NewBatchAction", "cs");
            if (string.IsNullOrEmpty(savePath))
                return;

            savePath = savePath.Replace(" ", "");
            var fileName = Path.GetFileNameWithoutExtension(savePath);
            var templatePath = Path.Combine(AbsPathToAssets, BatchActionScriptPath, "Core/BatchActionTemplate.cs");
            var templateText = File.ReadAllText(templatePath);
            templateText = templateText.Replace("BatchActionTemplate", fileName);

            File.WriteAllText(savePath, templateText);

            AssetDatabase.Refresh();

            var relativeSavePath = savePath.Substring(savePath.IndexOf("Assets"));
            AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<MonoScript>(relativeSavePath));
        }

        [Button("View Folder", ButtonHeight = 30, Icon = SdfIconType.Folder2Open)]
        [HorizontalGroup("Buttons", width: 150)]
        private void OpenFolder()
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(BatchActionScriptPath + "/Core");
        }

        [Button("Tutorials", ButtonHeight = 30, Icon = SdfIconType.CameraVideo)]
        [HorizontalGroup("Buttons", width: 150)]
        private void Tutorials()
        {
            Application.OpenURL("https://drive.google.com/drive/folders/1T11DmwY5445SV9Oe2tBsmnUXImEHekts");
        }
    }
}
#endif