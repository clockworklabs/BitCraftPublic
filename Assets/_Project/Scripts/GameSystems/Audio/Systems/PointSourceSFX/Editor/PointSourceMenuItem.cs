#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BitCraft.Audio
{
    [Serializable]
    public class PointSourceMenuItem
    {
        [ReadOnly]
        [PreviewField(Height = 50)]
        [LabelText("@Entity?.name")]
        [VerticalGroup("Header")]
        public GameObject Entity;

        [HideInInspector]
        public PointSourceEntity PointSourceEntity;

        public bool IsEntity => PointSourceEntity != null;
        public bool IsPrefab => !IsEntity;

        private AudioHub audioHub;

        public PointSourceMenuItem(GameObject entity, AudioHub audioHub)
        {
            this.audioHub = audioHub;
            Entity = entity;

            PointSourceEntity = entity.GetComponentInChildren<PointSourceEntity>();
        }

        [Button("Open Prefab", Icon = SdfIconType.Folder, Stretch = false, ButtonAlignment = 1)]
        [HorizontalGroup("Header/Buttons")]
        public void OpenPrefab()
        {
            if (!Entity)
                return;

            string assetPath = AssetDatabase.GetAssetPath(Entity);
            var stage = PrefabStageUtility.OpenPrefab(assetPath);

            var transformToPing = stage.prefabContentsRoot.GetComponentInChildren<PointSourceEntity>().transform;
            Selection.activeTransform = transformToPing;
            EditorGUIUtility.PingObject(transformToPing);
        }

        [Button("", Icon = SdfIconType.Trash, Stretch = false, ButtonAlignment = 1)]
        [HorizontalGroup("Header/Buttons", width: 20)]
        public void Delete()
        {
            if (!Entity)
                return;

            if (IsPrefab)
                DeletePrefab();
            else
                DeleteEntityAudio();
        }

        private void DeleteEntityAudio()
        {
            var confirm = EditorUtility.DisplayDialog("Delete", "Are you sure you want to clear out the point source audio for this entity?", "Delete", "Cancel");
            if (!confirm)
                return;

            var psEntityList = PointSourceEntities.LoadFromAssetDatabase();
            psEntityList.Remove(Entity);

            using (var editScope = new PrefabUtility.EditPrefabContentsScope(AssetDatabase.GetAssetPath(Entity)))
            {
                var psAudio = editScope.prefabContentsRoot.GetComponentInChildren<PointSourceEntity>().gameObject;
                UnityEngine.Object.DestroyImmediate(psAudio);
            }

            EditorUtility.SetDirty(psEntityList);
            AssetDatabase.SaveAssets();
            RebuildAudioHubTree();
        }

        private void DeletePrefab()
        {
            var confirm = EditorUtility.DisplayDialog("Delete", "Are you sure you want to delete this prefab?", "Delete", "Cancel");
            if (!confirm)
                return;

            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(Entity));
            RebuildAudioHubTree();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Called by PointSourceMenuItemProcessor")]
        private void OnGroupChanged()
        {
            PrefabUtility.SavePrefabAsset(Entity);
            RebuildAudioHubTree();
        }

        private void RebuildAudioHubTree()
        {
            audioHub.RebuildMenuTree();
        }
    }

    public class PointSourceMenuItemProcessor : OdinPropertyProcessor<PointSourceMenuItem>
    {
        private PointSourceMenuItem item;

        protected override void Initialize()
        {
            item = ValueEntry.SmartValue;
        }

        public override void ProcessMemberProperties(List<InspectorPropertyInfo> propertyInfos)
        {
            if (item.Entity == null)
                return;

            if (item.IsEntity)
            {
                propertyInfos.AddValue("Group",
                    getter: (ref PointSourceMenuItem item) =>
                    {
                        return item.PointSourceEntity.Group;
                    },
                    setter: (ref PointSourceMenuItem item, string val) =>
                    {
                        item.PointSourceEntity.Group = val;
                    },
                    new OnValueChangedAttribute("OnGroupChanged"), new DelayedAttribute());
            }

            propertyInfos.AddValue("Events",
                getter: (ref PointSourceMenuItem item) =>
                {
                    Transform parent = null;
                    if (item.IsEntity)
                        parent = item.PointSourceEntity.transform;
                    else
                        parent = item.Entity.transform;

                    List<string> children = new List<string>();
                    for (int i = 0; i < parent.childCount; i++)
                    {
                        var child = parent.GetChild(i);
                        bool isPrefab = PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject);

                        children.Add($"{parent.GetChild(i).name} {(isPrefab ? "[Prefab]" : "")}");
                    }
                    return children;
                },
                setter: null,
                new ListDrawerSettingsAttribute() { IsReadOnly = true, ShowFoldout = false }
                );
        }
    }
}
#endif