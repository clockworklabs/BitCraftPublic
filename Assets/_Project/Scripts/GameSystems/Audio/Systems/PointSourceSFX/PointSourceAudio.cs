using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;
using System.IO;
using System.Linq;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.Audio
{
    public class PointSourceAudio : MonoBehaviour
    {
        [FoldoutGroup("Add")]
        [SerializeField]
        [LabelWidth(100)]
        [LabelText("Event")]
        [InlineButton("AddRef", "Add", Icon = SdfIconType.Plus)]
        private EventReference refToAdd;

        [FoldoutGroup("Add")]
        [ShowInInspector]
        [LabelWidth(100)]
        [LabelText("Prefab")]
        [InlineButton("AddPrefab", "Add", Icon = SdfIconType.Plus)]
        [ValueDropdown("GetPSPrefabs")]
        private GameObject prefabToAdd;

        [FoldoutGroup("Prefab")]
        [ShowInInspector]
        [LabelWidth(130)]
        [LabelText("Convert to Prefab")]
        [InlineButton("SaveNew", "Convert", Icon = SdfIconType.Save)]
        [HideIf("IsPrefab")]
        [ValidateInput("ValidateSaveName")]
        private string saveNewName;

        [HorizontalGroup("Prefab/SaveExisting")]
        [ShowInInspector]
        [LabelWidth(130)]
        [LabelText("Prefab")]
        [ShowIf("IsPrefab")]
        [ReadOnly]
        private string saveExistingName;

        public const string PrefabPath = "Assets/_Project/StaticAssets/Prefabs/Audio/PointSources/";

#if UNITY_EDITOR

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void AddRef()
        {
            if (refToAdd.IsNull)
                return;

            string name = Path.GetFileName(refToAdd.Path);
            GameObject obj = new GameObject(name);
            obj.transform.parent = transform;

            var ps = obj.AddComponent<AudioEmitter>();
            ps.audioRef = new AudioReference(refToAdd);

            EditorUtility.SetDirty(obj);
            EditorGUIUtility.PingObject(obj);

            refToAdd = default;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void AddPrefab()
        {
            if (prefabToAdd == null)
                return;

            var obj = PrefabUtility.InstantiatePrefab(prefabToAdd, transform);

            EditorUtility.SetDirty(obj);
            EditorGUIUtility.PingObject(obj);

            prefabToAdd = null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private IEnumerable GetPSPrefabs()
        {
            var root = PrefabPath;

            return AssetDatabase.GetAllAssetPaths()
                .Where(x => x.StartsWith(root))
                .Select(x => x.Substring(root.Length))
                .Select(x => new ValueDropdownItem(Path.GetFileNameWithoutExtension(x), AssetDatabase.LoadAssetAtPath<GameObject>(root + x)));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void SaveNew()
        {
            if (saveNewName == null || saveNewName.Length <= 0)
                return;

            GameObject newObj = new GameObject(saveNewName);

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                transform.GetChild(i).SetParent(newObj.transform);
            }

            newObj.transform.SetParent(transform);
            newObj.AddComponent<PointSourceAudio>();

            string path = $"{PrefabPath}/Audio_{saveNewName}.prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(newObj, path, InteractionMode.UserAction);

            saveNewName = "";
            EditorUtility.SetDirty(this);
            EditorUtility.SetDirty(newObj);
        }

        [HorizontalGroup("Prefab/SaveExisting", Width = 80)]
        [ShowIf("IsPrefab")]
        [Button("Overwrite", Icon = SdfIconType.Save, Stretch = false)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void SaveExisting()
        {
            var confirm = EditorUtility.DisplayDialog("Save", $"Are you sure you want to save this prefab? All other point sources using '{saveExistingName}' will get this change.", "Save", "Cancel");
            if (!confirm)
                return;

            PrefabUtility.ApplyPrefabInstance(gameObject, InteractionMode.UserAction);

            EditorUtility.SetDirty(gameObject);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private bool IsPrefab()
        {
            var isPrefab = PrefabUtility.IsAnyPrefabInstanceRoot(gameObject);
            bool existingNameBlank = saveExistingName == null || saveExistingName.Length <= 0;

            if (isPrefab && existingNameBlank)
                saveExistingName = PrefabUtility.GetCorrespondingObjectFromSource(gameObject).name;

            return isPrefab;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private bool ValidateSaveName(string saveName, ref string errorMessage)
        {
            if (saveName == null || saveName.Length <= 0)
            {
                errorMessage = "Enter a prefab name.";
                return false;
            }

            var obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabPath}/Audio_{saveName}.prefab");
            if (obj != null)
            {
                errorMessage = $"A prefab with the name '{saveName}' already exists.";
                return false;
            }

            return true;
        }

#endif // UNITY_EDITOR
    }
}