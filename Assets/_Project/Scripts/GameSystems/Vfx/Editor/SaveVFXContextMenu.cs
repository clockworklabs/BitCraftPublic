#if ODIN_INSPECTOR
using UnityEditor;
using UnityEngine;

namespace BitCraft.VFX
{
    public class SaveVFXContextMenu
    {
        [MenuItem("CONTEXT/ParticleSystem/Save as VFX Prefab")]
        public static void SaveVFX(MenuCommand cmd)
        {
            // find topmost parent with a psys, check if prefab, offer to make prefab, warn if already in library.
            ParticleSystem ps = (ParticleSystem)cmd.context;
            var obj = ps.gameObject;
            bool isPrefab = PrefabUtility.IsAnyPrefabInstanceRoot(obj) || PrefabUtility.IsPartOfPrefabAsset(obj);

            Object prefabAsset = null;
            if (!isPrefab)
            {
                var savePath = EditorUtility.SaveFilePanel("Save Prefab", VfxLibrary.LibraryPath, obj.name, "prefab");
                if (string.IsNullOrEmpty(savePath))
                    return;

                prefabAsset = PrefabUtility.SaveAsPrefabAssetAndConnect(obj, savePath, InteractionMode.UserAction);
                var library = AssetDatabaseExtensions.DeepFindAssetOfType<VfxLibrary>(Vfx.VfxSOPath);
                library.Refresh();
            }
            else
            {
                EditorUtility.DisplayDialog("Save Prefab", "This gameobject is already a prefab.", "OK");
            }
        }
    }
}
#endif