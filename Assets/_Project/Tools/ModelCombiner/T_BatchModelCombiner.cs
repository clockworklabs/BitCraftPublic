// Mesh Combiner (Asset Store) is not redistributable; this internal art-pipeline tool needs it (BITCRAFT_MESHCOMBINER).
#if BITCRAFT_MESHCOMBINER
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BitCraft._Project.StaticAssets.InProgress.Tree_package;
using UnityEngine;
using UnityEngine.VFX;
using System.Text.RegularExpressions;
using BitCraft.VFX;
using BitCraft.VFX.Emitters;
using SpacetimeDB.BSATN;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft
{
    public class T_BatchModelCombiner : MonoBehaviour
    {
        public GameObject Container;

        public string FolderPath = "_Project/StaticAssets/CombinedModels";

        public bool DestroyCombinedChildren = true;
        public bool OverwriteExistingFiles = true;
        public bool CreateLODGroup = false;
        public bool PrintStats = true;
        public bool GenerateUVMap = true;

        public int Count;
        public int Max;
        public bool Combining = false;

        public bool CombineLODGroupsForNestedPrefabs;
        public bool CombineLODMeshesWithinEachNonPrefabLODGroup = true;

        private StringBuilder _statsStringBuilder = new();

        public string StatsFolderPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

        public void OnEnable()
        {
            if (Container == null)
            {
                Container = gameObject;
            }
        }

        public IEnumerator BatchCombineEachCo()
        {
            var folderPath = FolderPath;
            Count = 0;
            Max = Container.transform.childCount;
            _statsStringBuilder.Clear();

            try
            {
                for (int i = 0; i < Container.transform.childCount; i++)
                {
                    FolderPath = folderPath;
                    Count++;

                    var prefabInstanceToCombineMeshes = Container.transform.GetChild(i);
                    var modelCombiner = new T_ModelCombiner(prefabInstanceToCombineMeshes.gameObject, FolderPath,
                        _statsStringBuilder, DestroyCombinedChildren, CombineLODGroupsForNestedPrefabs, CreateLODGroup,
                        GenerateUVMap, OverwriteExistingFiles);
                    modelCombiner.Combine();
                }

                if (PrintStats)
                {
                    var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                        $"ModelCombinerStats_{DateTime.Now:yy-MM-dd-mm-ss}.txt");
                    File.WriteAllText(path, _statsStringBuilder.ToString());
                }
            }
            catch (Exception e)
            {
                Debug.Log(e);
            }
            finally
            {
                Combining = false;
                FolderPath = folderPath;
            }

            yield return null;
        }

        public void CombineStatFiles()
        {
            var dir = StatsFolderPath;
            var sb = new StringBuilder();
            var resourcesPrinted = new HashSet<string>();

            var resourceLines = new List<string>();
            foreach (var path in Directory.GetFiles(dir))
            {
                var s = File.ReadAllText(path);
                foreach (var line in s.Split('\n'))
                {
                    var resourceName = line.Split(':').First();
                    resourceName = Regex.Replace(resourceName, @"\s+", "");
                    if (!resourcesPrinted.Add(resourceName)) continue;

                    resourceLines.Add(line);
                }
            }

            var rank = true;
            //rank based on initial mesh count
            if (rank)
            {
                var ranked = new List<KeyValuePair<int, string>>();
                foreach (var line in resourceLines)
                {
                    var splitSpace = line.Split(' ');
                    if (splitSpace.Length < 2) continue;
                    var countPreString = splitSpace[1];
                    if (!int.TryParse(countPreString, out var countPre)) continue;
                    ranked.Add(new KeyValuePair<int, string>(countPre, line));
                }

                resourceLines = ranked.OrderByDescending(a => a.Key).Select(a => a.Value).ToList();
            }
            //alphabetical
            else
            {
                resourceLines.Sort();
            }

            foreach (var line in resourceLines)
            {
                sb.Append($"{line}\n");
            }

            var printPath = Path.Combine(StatsFolderPath,
                $"CombinedModelCombinerStats_{DateTime.Now:yy-MM-dd-mm-ss}.txt");
            File.WriteAllText(printPath, sb.ToString());
        }

    }
}
#endif
