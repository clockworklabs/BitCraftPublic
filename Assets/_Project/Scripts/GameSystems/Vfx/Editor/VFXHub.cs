#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities;
using Sirenix.Utilities.Editor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.VFX.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BitCraft.VFX
{
    public class VFXHub : OdinMenuEditorWindow
    {
        [MenuItem("BitCraft/VFX Hub %W")]
        private static void ShowWindow()
        {
            GetWindow(typeof(VFXHub), false, "VFX Hub");
        }

        public void RebuildMenuTree()
        {
            ForceMenuTreeRebuild();
        }

        private void OnInspectorUpdate()
        {
            // For live-updating debug views.
            Repaint();
        }

        protected override void OnImGUI()
        {
            SirenixEditorGUI.Title("VFX Hub", "Manage your VFX in one friendly editor!", TextAlignment.Center, true);
            EditorGUILayout.Space();

            base.OnImGUI();
        }

        protected override OdinMenuTree BuildMenuTree()
        {
            var tree = new OdinMenuTree(false)
            {
                {"VFX Library", Find<VfxLibrary>(), SdfIconType.Book},
                {"Animation Events", new AnimationEventVFXCreator(this), SdfIconType.Play}
            };

            tree.AddAllAssetsAtPath("Animation Events", Vfx.VfxSOPath, typeof(AnimationEventVfx), true, true);

            tree.Selection.SelectionConfirmed -= OnDoubleClickItem;
            tree.Selection.SelectionConfirmed += OnDoubleClickItem;

            return tree;
        }

        private void OnDoubleClickItem(OdinMenuTreeSelection selected)
        {
            ScriptableObject obj = selected.SelectedValue as ScriptableObject;
            if (obj)
                EditorGUIUtility.PingObject(obj);
        }

        private T Find<T>() where T : Object
        {
            return AssetDatabaseExtensions.DeepFindAssetOfType<T>(Vfx.VfxSOPath);
        }
    }
}
#endif