using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

namespace BitCraft
{
    public static class T_ModelCombinerUtilities
    {
        public static readonly int BillboardProperty = Shader.PropertyToID("_Billboard");

        public static Component CopyComponent(Component original, GameObject destination)
        {
            System.Type type = original.GetType();
            Component copy = destination.AddComponent(type);
            // Copied fields can be restricted with BindingFlags
            System.Reflection.FieldInfo[] fields = type.GetFields();
            foreach (System.Reflection.FieldInfo field in fields)
            {
                field.SetValue(copy, field.GetValue(original));
            }

            return copy;
        }

        public static void CleanUpLODGroups(GameObject obj)
        {
            var lodGroups = obj.GetComponentsInChildren<LODGroup>();

            //remove null renderers
            foreach (var lodGroup in lodGroups)
            {
                var lods = lodGroup.GetLODs();
                var lodsNew = new List<LOD>();
                for (int i = 0; i < lodGroup.lodCount; i++)
                {
                    var lod = lods[i];

                    var rendsNew = new List<Renderer>();
                    for (int j = 0; j < lod.renderers.Length; j++)
                    {
                        var rend = lod.renderers[j];
                        if (rend == null ||
                            !rend.gameObject.activeInHierarchy) continue;

                        rendsNew.Add(rend);
                    }

                    lod.renderers = rendsNew.ToArray();
                    lodsNew.Add(lod);
                }

                lodGroup.SetLODs(lodsNew.ToArray());
            }

            foreach (var lodGroup in lodGroups)
            {
                var lods = lodGroup.GetLODs();

                //add missing renderers to LOD 0
                var lod0Rends = lods[0].renderers.ToList();
                foreach (var rend in lodGroup.GetComponentsInChildren<Renderer>())
                {
                    if (lods.Any(a => a.renderers.Any(b => b.gameObject == rend.gameObject))) continue;
                    if (rend == null ||
                        rend.GetComponent<ParticleSystemRenderer>() != null) continue;

                    lod0Rends.Add(rend);
                }

                lods[0].renderers = lod0Rends.ToArray();
                lodGroup.SetLODs(lods);
            }

            //add missing renderers
            foreach (var lodGroup in lodGroups)
            {
                //no renderers on LOD, destroy
                if (lodGroup.GetLODs().All(a => a.renderers.Length == 0))
                {
                    Object.DestroyImmediate(lodGroup);
                }
            }
        }

        public static bool IgnoreCombineMesh(Renderer rend, bool checkMat)
        {
            return rend == null ||
                   !rend.enabled ||
                   rend.GetComponent<T_IgnoreThisDuringModelCombine>() != null ||
                   rend.GetComponent<ParticleSystemRenderer>() != null ||
                   rend.GetComponent<VisualEffect>() != null ||
                   rend.GetComponent<ParticleSystem>() != null ||

                   (checkMat &&
                    (rend.gameObject.name.Equals("Impostor", StringComparison.InvariantCultureIgnoreCase) ||
                     rend.sharedMaterials.Any(a => a.HasProperty(BillboardProperty) &&
                                                   a.GetInt(BillboardProperty) == 1)));
        }


#if BITCRAFT_MESHCOMBINER
        public static MeshCombiner CreateAndInitializeMeshCombiner(GameObject gameObj, List<MeshFilter> toIgnore,
            bool destroyCombinedChildren, bool createLODGroup, string folderPath, bool generateUVMap)
        {
            var meshCombiner = gameObj.AddComponent<MeshCombiner>();
            meshCombiner.meshFiltersToSkip = toIgnore.ToArray();
            meshCombiner.DestroyCombinedChildren = destroyCombinedChildren && !createLODGroup;
            meshCombiner.DeactivateCombinedChildren = !destroyCombinedChildren && !createLODGroup;
            meshCombiner.CreateMultiMaterialMesh = true;
            meshCombiner.FolderPath = folderPath;
            meshCombiner.GenerateUVMap = generateUVMap;

            return meshCombiner;
        }
#endif


        public static List<MeshFilter> GetFiltersInEachOtherLOD(LODGroup lodGroup, int i)
        {
            var filters = new List<MeshFilter>();
            var lods = lodGroup.GetLODs();
            for (int j = 0; j < lodGroup.lodCount; j++)
            {
                if (j == i) continue;

                var lod = lods[j];

                foreach (var rend in lod.renderers)
                {
                    var filter = rend.GetComponent<MeshFilter>();
                    if (filter == null) continue;

                    filters.Add(filter);
                }
            }

            return filters;
        }
    }
}