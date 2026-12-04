#if ODIN_INSPECTOR
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class GenerateToolMeshScriptableObjects : BatchAction
    {
        protected override string Description => "Generates the MeshAndMaterials scriptable objects for all tools. " +
                                                 "Names each one in the format of 'T<Tier>_<ToolType>_<Rarity>' " +
                                                 "e.g. 'T5_Axe_Rare'." +
                                                 "Does not link the Equipment entry to this, run the funnel up for that.";
        protected override void Execute()
        {
            var counter = 0;
            var settings = AddressableAssetSettingsDefaultObject.Settings;

            var meshTypes = StaticDataHelper.LoadGlobals<ToolMeshType>();
            foreach (var toolType in StaticDataCache<ToolType>.Get())
            {
                var meshType = meshTypes.First(mt => mt.meshTypeName == toolType.DisplayName);
                var toolName = toolType.DisplayName;
                var expectedToolFileName = toolName;
                if (toolName == "Knife")
                {
                    expectedToolFileName = "RoundKnife";
                }
                if (toolName == "Rod")
                {
                    expectedToolFileName = "FishingRod";
                }
                if (toolName == "Mallet" || toolName == "Pot")
                {
                    continue;
                }

                for (int rarityInt = (int)Rarity.Common; rarityInt <= (int)Rarity.Mythic; rarityInt++)
                {
                    var rarity = (Rarity)rarityInt;
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(
                        $"Assets/_Project/StaticAssets/FBXs/Equipment/GenericTools_Skinned/Tool_{expectedToolFileName}_{rarity}.fbx");
                    Debug.Log($"Load Assets/_Project/StaticAssets/FBXs/Equipment/GenericTools_Skinned/Tool_{expectedToolFileName}_{rarity}.fbx");
                    Debug.Log($"Found {mesh.name}");

                    for (int tier = rarityInt; tier <= 10; tier++)
                    {
                        var matName = $"Tool_{expectedToolFileName}_{rarity}_T{tier}";
                        var mat = AssetDatabase.LoadAssetAtPath<Material>(
                            $"Assets/_Project/StaticAssets/Materials/Equipment/{matName}.mat");

                        Debug.Log($"Load Assets/_Project/StaticAssets/Materials/Equipment/{matName}.mat");
                        Debug.Log($"Found {mat.name}");

                        var so = ScriptableObject.CreateInstance<EquipmentMeshAndMaterials>();
                        so.name = $"T{tier}_{toolName}_{rarity}";
                        so.meshType = new GlobalPicker<ToolMeshType> { obj = meshType };
                        so.mesh = mesh;
                        so.materials = new List<Material> { mat };

                        if (toolName == "Quill")
                        {
                            so.materials.Insert(0, AssetDatabase.LoadAssetAtPath<Material>(
                                $"Assets/_Project/StaticAssets/Materials/Equipment/Tool_Book_{rarity}_T{tier}.mat"));

                            Debug.Log($"Load Assets/_Project/StaticAssets/Materials/Equipment/Tool_Book_{rarity}_T{tier}.mat");
                            Debug.Log($"Found {so.materials[0].name}");
                        }

                        if (toolName == "Chisel")
                        {
                            so.materials.Add(AssetDatabase.LoadAssetAtPath<Material>(
                                $"Assets/_Project/StaticAssets/Materials/Equipment/Tool_ChiselHammer_{rarity}_T{tier}.mat"));

                            Debug.Log($"Assets/_Project/StaticAssets/Materials/Equipment/Tool_ChiselHammer_{rarity}_T{tier}.mat");
                            Debug.Log($"Found {so.materials[1].name}");
                        }


                        var savePath =
                            $"Assets/_Project/StaticAssets/_AddressedAssets/ScriptableObjects/Customization/Equipment/{so.name}.asset";
                        AssetDatabase.CreateAsset(so, savePath);
                        var guid = AssetDatabase.AssetPathToGUID(savePath);
                        var group = settings.DefaultGroup;
                        var entry = settings.CreateOrMoveEntry(guid, group, readOnly: false, postEvent: true);
                        entry.address = $"ScriptableObjects/Customization/Equipment/{so.name}";
                        settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, entry, postEvent: true);
                    }

                }
                counter++;
            }

            Debug.Log($"Done processing {counter} items.");
            AssetDatabase.SaveAssets();
        }
    }
}
#endif