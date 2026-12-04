#if ODIN_INSPECTOR
using System;
using System.Linq;
using FMODUnity;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace BitCraft.StaticData
{
    public class StaticDataEditor : OdinMenuEditorWindow
    {
        public static StaticDataEditor Instance { get; private set; }

        private static Type[] tableTypes = TypeCache.GetTypesDerivedFrom<StaticDataScriptableObject>()
            .Where(t => !t.IsAbstract && !t.IsInterface)
            .OrderBy(t => t.Name)
            .ToArray();

        [MenuItem("BitCraft/Static Data Editor &`")]
        private static void ShowWindow()
        {
            GetWindow<StaticDataEditor>(false, "Static Data Editor");
        }

        public void RebuildTree()
        {
            ForceMenuTreeRebuild();
        }

        public void UpdateLabelLoadPercent(Type tableInspectorType, string tableName, float loadProgress, OdinMenuTree tree = null)
        {
            tree ??= MenuTree;
            var menuItem = tree.EnumerateTree().FirstOrDefault(menuItem => menuItem.Value?.GetType() == tableInspectorType);
            if (menuItem == null)
            {
                return;
            }
            var percentString = $"{loadProgress * 100.0f:0.#}%";

            switch (loadProgress)
            {
                case <= 0.0f:
                    menuItem.SdfIcon = SdfIconType.Circle;
                    menuItem.SdfIconColor = Color.grey;
                    menuItem.Name = $"{tableName}";
                    break;
                case >= 1.0f:
                    menuItem.SdfIcon = SdfIconType.CheckCircle;
                    menuItem.SdfIconColor = Color.green;
                    menuItem.Name = $"{tableName}";
                    break;
                default:
                    menuItem.SdfIcon = SdfIconType.Circle;
                    menuItem.SdfIconColor = Color.yellow;
                    menuItem.Name = $"{tableName} {percentString}";
                    break;
            }

            Repaint();
        }

        protected override void OnImGUI()
        {
            SirenixEditorGUI.Title("Static Data Editor", "Manage static data in one friendly editor!", TextAlignment.Center, true);
            EditorGUILayout.Space();
            base.OnImGUI();
        }

        protected override OdinMenuTree BuildMenuTree()
        {
            Instance = this;
            var tree = new OdinMenuTree(false);

            var conf = tree.Config;
            conf.DrawSearchToolbar = true;
            tree.Config = conf;

            tree.Add("Options", new SdeOptions(), SdfIconType.GearFill);
            AddTables(tree);
            AddGlobals(tree);

            tree.Selection.SelectionConfirmed -= OnDoubleClick;
            tree.Selection.SelectionConfirmed += OnDoubleClick;

            return tree;
        }

        private void OnDoubleClick(OdinMenuTreeSelection selection)
        {
            var obj = selection.SelectedValue;
            var unityObj = obj as Object;
            Object objToSelect = null;

            var isAsset = unityObj != null && !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(unityObj));
            if (isAsset)
            {
                objToSelect = unityObj;
            }
            else if (obj is ITableInspector tInsp)
            {
                objToSelect = tInsp.FirstEntry;
            }

            if (objToSelect != null)
            {
                Selection.activeObject = objToSelect;
                EditorGUIUtility.PingObject(objToSelect);
            }
        }

        private void AddGlobals(OdinMenuTree tree)
        {
            tree.AddAllAssetsAtPath("Globals", StaticDataHelper.StaticDataGlobalsPath, typeof(ScriptableObject), includeSubDirectories: true).SortMenuItemsByName();
        }

        private void AddTables(OdinMenuTree tree)
        {
            foreach (var tableType in tableTypes)
            {
                var tableLoadData = TableInspectorLoader.AllLoads[tableType];
                tree.Add(tableType.Name, tableLoadData.TableInspector, SdfIconType.Circle);
                UpdateLabelLoadPercent(tableLoadData.TableInspector.GetType(), tableType.Name, tableLoadData.LoadProgress, tree);
            }
        }
    }
}
#endif
