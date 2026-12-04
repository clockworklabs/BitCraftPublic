using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.VFX
{
    public class VFXBench_RecipePerformanceSpawner : MonoBehaviour
    {
        [Serializable]
        private class Group
        {
            public AnimationSet anim;
            public List<RecipePerformance> Perfs { get; set; }
        }

        private List<Group> groups;

        public Transform spawnsParent;
        public GameObject displayGroupPrefab;
        public GameObject animatedPlayerCharPrefab;
        public float verticalSpacing;
        public float horizontalSpacing;
        public float displaySize;

#if UNITY_EDITOR
        [Button]
        public void Spawn()
        {
            for (int i = spawnsParent.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(spawnsParent.GetChild(i).gameObject);
            }

            PopulateGroups();

            float z = 0;
            foreach (var group in groups)
            {
                Spawn(group, z);
                z -= verticalSpacing;
            }
        }

        private void PopulateGroups()
        {
            groups = StaticDataHelper.LoadGlobals<AnimationSet>()
                .Select(set => new Group() { anim = set }).ToList();
            
            foreach (var group in groups)
            {
                group.Perfs = StaticDataHelper.LoadGlobals<RecipePerformance>()
                    .Where(r => r.animationSet == group.anim)
                    .ToList();
            }
        }

        private void Spawn(Group group, float z)
        {
            var groupObj = (GameObject)PrefabUtility.InstantiatePrefab(displayGroupPrefab, transform);
            groupObj.transform.parent = spawnsParent;
            var groupComponent = groupObj.GetComponent<VFXBench_DisplayGroup>();
            groupObj.transform.localPosition = new Vector3(0, 0, z);

            groupComponent.Setup(displaySize, horizontalSpacing, group.anim.name);
            groupObj.name = group.anim.name;

            var slot = 0;
            foreach (var perf in group.Perfs)
            {
                var display = groupComponent.AddDisplay(animatedPlayerCharPrefab, slot, perf.DetermineFriendlyName());
                
                var spawnedPlayer = display.SpawnedPrefab;
                var toolTransform = spawnedPlayer.transform.DeepFind("Tool_R");
                toolTransform.GetComponent<SkinnedMeshRenderer>().sharedMesh = GetMeshForPerformance(perf);
                spawnedPlayer.transform.forward = Vector3.back;

                var previewer = display.gameObject.AddComponent<VfxBench_RecipePerformancePreview>();
                previewer.performance = perf;
                previewer.animator = spawnedPlayer.GetComponentInChildren<Animator>();

                slot++;
            }
        }

        private Mesh GetMeshForPerformance(RecipePerformance perf)
        {
            if (perf.toolMeshType.obj.name == "NoTool")
            {
                return null;
            }
            
            return StaticDataCache<Equipment>
                .Get()
                .Where(e => e.item.tier >= 1 && e.item.tier <= 5)
                .Select(e => e.visibleMeshes.FirstOrDefault(m =>
                        (m.editorAsset as EquipmentMeshAndMaterials)?.meshType.obj == perf.toolMeshType.obj)
                    ?.editorAsset as EquipmentMeshAndMaterials)
                .First(m => m != null).mesh;
        }
#endif
    }
}