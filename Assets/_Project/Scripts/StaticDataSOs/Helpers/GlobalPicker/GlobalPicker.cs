using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Windows;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.StaticData
{
    public class DisableGlobalPickerAttribute : Attribute
    {
    }

    public abstract class GlobalPicker
    {
    }

    [Serializable, InlineProperty]
    public class GlobalPicker<T> : GlobalPicker where T : ScriptableObject
    {
        [HideLabel, ValueDropdown("GetItems"), HorizontalGroup, DisableIf("ShouldDisableDropdown")]
        [FormerlySerializedAs("pointGroup")]
        public T obj;

#if UNITY_EDITOR && ODIN_INSPECTOR
        protected virtual string Editor_GetDropdownItemName(T obj)
        {
            return obj.name;
        }

        protected virtual string GetNewObjectName(ScriptableObject obj)
        {
            return "NewObj";
        }
        
        public override string ToString()
        {
            return obj != null ? obj.ToString() : "null";
        }

        protected virtual void Editor_SetupNewObjectFields(T newObj) { }
        protected virtual void Editor_OnNewObjectedCreated(T newObj) { }

        private bool ShouldDisableDropdown(InspectorProperty prop)
        {
            return prop.FindParent(p => p.ValueEntry?.WeakSmartValue is GlobalPicker, false)?
                .GetAttribute<DisableGlobalPickerAttribute>() != null;
        }
        
        private IEnumerable<ValueDropdownItem> GetItems()
        {
            return StaticDataHelper.LoadGlobals<T>()
                .Select(p => new ValueDropdownItem(Editor_GetDropdownItemName(p), p));
        }

        
        [Button(SdfIconType.ArrowClockwise, ""), HorizontalGroup(Width = 20)]
        private void Refresh()
        {
            StaticDataHelper.RefreshGlobals<T>();
        }
        
        [Button(SdfIconType.Cursor, ""), HorizontalGroup(Width = 20)]
        private void Select()
        {
            if (obj == null)
            {
                return;
            }

            Selection.activeObject = obj;
            GUIHelper.PingObject(obj);
        }

        [Button(SdfIconType.Plus, ""), HorizontalGroup(Width = 20)]
        private void Create()
        {
            var newObj = ScriptableObject.CreateInstance<T>();
            Editor_SetupNewObjectFields(newObj);
            CreateNewGlobalWindow.Open(AssignNew, newObj, GetNewObjectName);
        }
        
        [Button(SdfIconType.Pencil, ""), HorizontalGroup(Width = 20)]
        private void Edit()
        {
            if (obj == null)
            {
                return;
            }

            StaticDataHelper.OpenInspectorWindowNearCursor(obj);
        }

        private void AssignNew(ScriptableObject p)
        {
            obj = (T)p;
            StaticDataHelper.RefreshGlobals<T>();
            Editor_OnNewObjectedCreated(obj);
        }

        [Button(SdfIconType.Trash, ""), HorizontalGroup(Width = 20)]
        private void Delete()
        {
            if (obj == null)
            {
                return;
            }

            var confirm = EditorUtility.DisplayDialog("Delete",
                "When deleting this object, any other static data that references it will have null references. " +
                "Be sure to run an odin validation scan afterwards to check for this." +
                "\n\nAre you sure you want to delete this object?", "OK", "Cancel");
            if (!confirm)
            {
                return;
            }

            StaticDataHelper.RefreshGlobals<T>();
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(obj));
        }
#endif
    }

#if UNITY_EDITOR && ODIN_INSPECTOR
    [Serializable]
    public class CreateNewGlobalWindow : OdinEditorWindow
    {
        [HideLabel, InlineEditor(InlineEditorObjectFieldModes.CompletelyHidden)]
        public ScriptableObject obj;

        private Action<ScriptableObject> _onCreated;
        private Func<ScriptableObject, string> _getName;

        public static void Open(Action<ScriptableObject> onCreated, ScriptableObject newObject, Func<ScriptableObject, string> getName)
        {
            var w = GetWindow<CreateNewGlobalWindow>();
            w.obj = newObject;
            w._onCreated = onCreated;
            w._getName = getName;
            w.Show();
        }

        [Button(Icon = SdfIconType.FileEarmark, ButtonHeight = 30)]
        public void Create()
        {
            obj.name = _getName?.Invoke(obj) ?? "NewObj";
            _getName = null;
            
            var folderName = obj.GetType().Name;
            var pathToFolder = $"{StaticDataHelper.StaticDataGlobalsPath}/{folderName}";
            if (!AssetDatabase.IsValidFolder(pathToFolder))
            {
                AssetDatabase.CreateFolder(StaticDataHelper.StaticDataGlobalsPath, folderName);
            }
            var absoluteSavePath = EditorUtility.SaveFilePanel("Save", pathToFolder, obj.name, "asset");
            if (string.IsNullOrEmpty(absoluteSavePath))
                return;
            int assetsIndex = absoluteSavePath.IndexOf("Assets/", StringComparison.Ordinal);
            var relativeSavePath = absoluteSavePath.Substring(assetsIndex);
            
            AssetDatabase.CreateAsset(obj, relativeSavePath);
            _onCreated?.Invoke(obj);
            _onCreated = null;
            Close();
            AssetDatabase.SaveAssets();
        }
    }
#endif
}