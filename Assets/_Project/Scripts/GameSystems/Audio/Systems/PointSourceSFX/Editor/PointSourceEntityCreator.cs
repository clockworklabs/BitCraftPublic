#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
using Sirenix.Utilities.Editor;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Audio
{
    public class PointSourceEntityCreator
    {
        [Title("Create New")]
        [ValueDropdown("GetPrefabs", DoubleClickToConfirm = true, IsUniqueList = true)]
        [OnValueChanged("OnEntityChanged")]
        public List<GameObject> entities;

        [PreviewField(height: 250, Sirenix.OdinInspector.ObjectFieldAlignment.Center)]
        [ReadOnly]
        [HideLabel]
        [ShowIf("@this.entities != null && this.entities.Count > 0")]
        public GameObject entityPreview;

        private AudioHub audioHub;

        public PointSourceEntityCreator(AudioHub audioHub)
        {
            this.audioHub = audioHub;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private IEnumerable GetPrefabs()
        {
            return AssetUtilities.GetAllAssetsOfType(typeof(GameObject), "Assets/_Project/StaticAssets")
                .Where(gObj => IsValidChoice(gObj as GameObject))
                .OrderBy(gObj => gObj.name);
        }

        private bool IsValidChoice(GameObject obj)
        {
            PointSourceAudio a = obj.GetComponentInChildren<PointSourceAudio>();
            if (a)
                return false;

            return true;
        }

        [Button(ButtonHeight = 45, Icon = SdfIconType.FileEarmarkPlusFill)]
        [ShowIf("@this.entities != null && this.entities.Count > 0")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void Create()
        {
            if (entities == null || entities.Count <= 0)
                return;

            var psEntityList = PointSourceEntities.LoadFromAssetDatabase();

            foreach (GameObject prefab in entities)
            {
                if (!IsValidChoice(prefab))
                    continue;

                using (var editScope = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(prefab)))
                {
                    GameObject audioRoot = new GameObject("Point Source Audio");
                    audioRoot.transform.SetParent(editScope.prefabContentsRoot.transform);

                    audioRoot.AddComponent<PointSourceEntity>();
                    audioRoot.AddComponent<PointSourceAudio>();
                }

                psEntityList.Add(prefab);
            }

            EditorUtility.SetDirty(psEntityList);
            AssetDatabase.SaveAssets();

            entities.Clear();
            audioHub.RebuildMenuTree();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin callback")]
        private void OnEntityChanged()
        {
            if (entities != null && entities.Count > 0)
                entityPreview = entities[0];
        }
    }
}
#endif