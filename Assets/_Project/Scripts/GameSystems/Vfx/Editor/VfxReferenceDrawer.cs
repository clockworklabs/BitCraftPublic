#if ODIN_INSPECTOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace BitCraft.VFX
{
    public class VfxReferenceDrawer : OdinValueDrawer<VfxReference>
    {
        private VfxLibrary _library;
        private List<string> _dropdownItems;
        private List<int> _selectedItems;
        private bool _initializedFully;

        protected override void Initialize()
        {
            base.Initialize();

            int selectedIndex = 0;

            _library = VfxLibrary.Asset;
            if (!_library)
                return;

            _library.Refresh();

            _dropdownItems = _library.entries
                .Select(e =>
                {
                    string path = AssetDatabase.GetAssetPath(e.prefab);

                    path = Path.GetRelativePath(VfxLibrary.LibraryPath, path);

                    var dir = Path.GetDirectoryName(path);
                    dir = dir.Replace('\\', '/');
                    if (!string.IsNullOrEmpty(dir))
                        dir += "/";

                    path = dir + e.key;

                    if (e.key == ValueEntry.SmartValue.key)
                        selectedIndex = _library.entries.IndexOf(e);

                    return path;
                }).ToList();

            _dropdownItems.Insert(0, "None");
            if (selectedIndex > 0)
                selectedIndex++;

            _selectedItems = new List<int> { selectedIndex };

            _initializedFully = true;
        }

        protected override void DrawPropertyLayout(GUIContent label)
        {
            if (!_initializedFully)
            {
                Initialize();
                return;
            }

            bool dirty = false;
            var value = ValueEntry.SmartValue;
            Rect rect = EditorGUILayout.GetControlRect();

            Rect dropdownRect = rect;
            Rect button1Rect = rect;
            Rect button2Rect = rect;

            dropdownRect.xMax = dropdownRect.xMax - 61;

            button1Rect.xMin = button1Rect.xMax - 59;
            button1Rect.xMax = button1Rect.xMax - 31;

            button2Rect.xMin = button2Rect.xMax - 29;

            bool changedDropdown =
                SirenixEditorFields.Dropdown<string>(dropdownRect, label, _selectedItems, _dropdownItems, false);

            if (changedDropdown)
            {
                var index = _selectedItems[0];

                string key = "";
                if (index > 0)
                    key = Path.GetFileName(_dropdownItems[index]);

                value.key = key;
                dirty = true;
            }

            // Select in library
            if (SirenixEditorGUI.SDFIconButton(button1Rect, "", SdfIconType.Cursor))
            {
                if (_library.TryGet(ValueEntry.SmartValue.key, out var entry))
                    GUIHelper.PingObject(entry.prefab);
            }

            // Play preview
            if (SirenixEditorGUI.SDFIconButton(button2Rect, "", SdfIconType.Play))
            {
                var vfx = TrySpawnSelectedVfx(true);
                if (vfx)
                    Selection.activeObject = vfx;
            }

            if (dirty)
                ValueEntry.SmartValue = value;
        }

        private GameObject TrySpawnSelectedVfx(bool parentToObject)
        {
            if (_library.TryGet(ValueEntry.SmartValue.key, out var entry))
            {
                var spawnTransform = GetTransformToSpawnAt();
                if (spawnTransform != null)
                {
                    var obj = (GameObject)PrefabUtility.InstantiatePrefab(entry.prefab);

                    obj.transform.position = spawnTransform.position;
                    obj.transform.rotation = spawnTransform.rotation * entry.prefab.transform.rotation;

                    if (parentToObject)
                    {
                        var scale = obj.transform.localScale;
                        obj.transform.SetParent(spawnTransform);
                        obj.transform.localScale = scale;
                    }

                    return obj;
                }
            }

            return null;
        }

        private Transform GetTransformToSpawnAt()
        {
            var vfxNodeProp = Property.FindParent(prop => prop.ValueEntry.WeakSmartValue is VfxNode, true);
            if (vfxNodeProp != null)
            {
                var node = (VfxNode)vfxNodeProp.ValueEntry.WeakSmartValue;
                if (node.location != null)
                {
                    return node.location;
                }
            }
            var behaviour = Property.SerializationRoot.ValueEntry.WeakSmartValue as MonoBehaviour;
            return behaviour != null ? behaviour.transform : null;
        }
    }
}
#endif