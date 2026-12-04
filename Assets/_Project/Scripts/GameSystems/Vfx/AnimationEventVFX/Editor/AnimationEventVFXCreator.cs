#if ODIN_INSPECTOR
using System.Collections;
using System.Linq;
using BitCraft.Audio;
using Sirenix.OdinInspector;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace BitCraft.VFX.Editor
{
    public class AnimationEventVFXCreator
    {
        [Title("Create New")]
        [ValueDropdown("GetAnimators")]
        [OnValueChanged("OnEntityChanged")]
        public GameObject entity;

        [PreviewField(height: 250, Sirenix.OdinInspector.ObjectFieldAlignment.Center)]
        [ReadOnly]
        [HideLabel]
        [ShowIf("@this.entity != null")]
        public GameObject entityPreview;

        private VFXHub _hub;

        public AnimationEventVFXCreator(VFXHub hub)
        {
            _hub = hub;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private IEnumerable GetAnimators()
        {
            return AssetUtilities.GetAllAssetsOfType(typeof(GameObject), "Assets/_Project/StaticAssets")
                .Where(gObj => IsValidChoice(gObj as GameObject))
                .OrderBy(gObj => gObj.name);
        }

        private bool IsValidChoice(GameObject obj)
        {
            Animator anim = obj.GetComponentInChildren<Animator>();
            if (!anim)
                return false;

            VFXAnimationEventListener listener = anim.GetComponent<VFXAnimationEventListener>();
            if (listener)
                return false;

            return true;
        }

        [Button(ButtonHeight = 45, Icon = SdfIconType.FileEarmarkPlusFill)]
        [ShowIf("@this.entity != null")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin Button")]
        private void Create()
        {
            if (!entity)
                return;

            if (!IsValidChoice(entity))
                return;

            var anim = entity.GetComponentInChildren<Animator>();
            anim.gameObject.AddComponent<VFXAnimationEventListener>();

            AnimationEventVfx vfx = ScriptableObject.CreateInstance<AnimationEventVfx>();
            vfx.Setup(entity);

            string path = $"{Vfx.VfxSOPath}/AnimationEvents/{entity.name}.asset";
            AssetDatabase.CreateAsset(vfx, path);
            AssetDatabase.SaveAssets();

            PrefabUtility.SavePrefabAsset(entity);
            AssetDatabase.SaveAssets();

            entity = null;

            _hub.RebuildMenuTree();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin callback")]
        private void OnEntityChanged()
        {
            entityPreview = entity;
        }
    }
}
#endif