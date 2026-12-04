#if UNITY_EDITOR
using BitCraft.GameSystems.AssetManagement;
using UnityEditor;
using UnityEngine;
using BitCraft.Spacetime;
using System;
using System.Linq;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets;
using System.IO;
using System.Collections.Generic;
using BitCraft.StaticData;
using UnityEngine.AddressableAssets;

public class GenerateFromStaticData
{
    [MenuItem("BitCraft/Customization/Generate New Entries")]
    private static void GenerateNewEntries()
    {
        GenerateCustomization(false);
    }


    [MenuItem("BitCraft/Customization/Overwrite All Entries")]
    private static void OverwriteAllEntries()
    {
        GenerateCustomization(true);
    }

    private static int modifiedCount = 0;
    private static int processedCount = 0;
    private static int totalCount = 0;

    private static void GenerateCustomization(bool overwrite)
    {
        processedCount = 0;
        modifiedCount = 0;
        totalCount = 0;

        var entries = StaticDataCache<Collectible>.Get().ToList();

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        AddressableAssetGroup g = settings.FindGroup("Remote Assets");

        // Addressable Path / Customization Entry
        var allCustomization = new Dictionary<string, ScriptableObject>();

        var allHairVariants = new List<string>();

        // Create MaskPatterns scriptable object
        CreateMaskPatternsObject(entries, overwrite);

        // Create scriptable objects for each entry
        foreach (var entry in entries)
        {
            var name = entry.collectibleName;
            var type = entry.type;
            var modelAddress = $"{CustomizationManager.ModelPrefix(type)}{entry.modelAssetName}";

            var variantIndex = entry.variant;
            var variant = modelAddress.Substring(modelAddress.LastIndexOf("/") + 1);
            var variantMaterial = entry.variantMaterial;

            ScriptableObject so = null;

            switch (type)
            {
                case CollectibleType.BodyColor:
                    so = ScriptableObject.CreateInstance(typeof(VariantList));
                    ((VariantList)so).variants = new Material[variantIndex + 1];
                    if (string.IsNullOrEmpty(variantMaterial))
                    {
                        ((VariantList)so).variants[variantIndex] = FindClosestMaterial(variant);
                    }
                    else
                    {
                        ((VariantList)so).variants[variantIndex] = FindClosestMaterial(variantMaterial);
                    }
                    break;
                case CollectibleType.ClothesArms:
                case CollectibleType.ClothesFeet:
                case CollectibleType.ClothesHead:
                case CollectibleType.ClothesLegs:
                case CollectibleType.ClothesTorso:
                    so = ScriptableObject.CreateInstance(typeof(BodyPart));
                    var bodyPartMaterial = string.IsNullOrEmpty(variantMaterial)
                        ? FindClosestMaterial(variant)
                        : FindClosestMaterial(variantMaterial);
                    var bodyPart = (BodyPart)so;
                    bodyPart.mesh = FindClosestMesh(variant);
                    bodyPart.SetMaterialVariant(variantIndex, new[] { bodyPartMaterial });
                    bodyPart.showsSkin = true; // default shows skin
                    break;
                case CollectibleType.Hair:
                    so = ScriptableObject.CreateInstance(typeof(HairPart));
                    ((HairPart)so).mesh = FindClosestMesh(variant);
                    ((HairPart)so).fullMesh = FindClosestMesh($"{variant}_FULL");
                    ((HairPart)so).frontMesh = FindClosestMesh($"{variant}_FRONT");
                    ((HairPart)so).bottomMesh = FindClosestMesh($"{variant}_BOTTOM");
                    ((HairPart)so).SetMaterialVariant(0, new[] { FindClosestMaterial(variant, "Hair/") });
                    break;
                case CollectibleType.Mask:
                    so = ScriptableObject.CreateInstance(typeof(AttachmentPart));
                    ((AttachmentPart)so).mesh = FindClosestMesh(variant);
                    break;
                case CollectibleType.FacialHair:
                case CollectibleType.FaceAccessory:
                case CollectibleType.ClothesBelt:
                case CollectibleType.ClothesCape:
                case CollectibleType.Crown:
                    so = ScriptableObject.CreateInstance(typeof(AttachmentPart));
                    var attachmentPart = (AttachmentPart)so;
                    attachmentPart.mesh = FindClosestMesh(variant);
                    attachmentPart.SetMaterialVariant(
                        variantIndex,
                        new[]
                        {
                            string.IsNullOrEmpty(variantMaterial)
                                ? FindClosestMaterial(variant)
                                : FindClosestMaterial(variantMaterial),
                        });
                    break;
                case CollectibleType.HairColor:
                    if (variantIndex > 0) // variant index 0 is selected by default with the mask
                    {
                        while (allHairVariants.Count < variantIndex) // < since variant 0 isn't listed
                        {
                            allHairVariants.Add(null);
                        }
                        allHairVariants[variantIndex-1] = entry.variantMaterial.Replace("*","");
                    }
                    break;
            }

            if (so != null)
            {
                so.name = name;
                if (allCustomization.ContainsKey(modelAddress))
                {
                    if (allCustomization[modelAddress] is AttachmentPart existingAttachmentPart && so is AttachmentPart newAttachmentPart)
                    {
                        var materialVariantCount = newAttachmentPart.materialVariants?.Length ?? 0;
                        for (int i = 0; i < materialVariantCount; i++)
                        {
                            var clothingMaterials = newAttachmentPart.GetClothingMaterialsForMigration(i);
                            if (clothingMaterials == null || clothingMaterials.Length == 0)
                            {
                                continue;
                            }

                            existingAttachmentPart.SetMaterialVariant(i, clothingMaterials);
                        }
                    }
                    else
                    {
                        // merge variants
                        var materials1 = ((VariantList)allCustomization[modelAddress]).variants;
                        var materials2 = ((VariantList)so).variants;
                        var variants = new Material[Mathf.Max(materials1.Length, materials2.Length)];
                        for (int i = 0; i < materials1.Length; i++)
                        {
                            if (materials1[i] != null)
                            {
                                variants[i] = materials1[i];
                            }
                        }
                        for (int i = 0; i < materials2.Length; i++)
                        {
                            if (materials2[i] != null)
                            {
                                variants[i] = materials2[i];
                            }
                        }
                        ((VariantList)allCustomization[modelAddress]).variants = variants;
                    }
                }
                else
                {
                    allCustomization[modelAddress] = so;
                }
            }
        }

        // Apply hair variant to each hair scriptable object
        foreach ((var _, var so) in allCustomization)
        {
            if (so is HairPart)
            {
                var hair = (HairPart)so;
                var baseHairMaterials = hair.GetClothingMaterialsForMigration(0);
                if (baseHairMaterials.Length == 0 || baseHairMaterials[0] == null)
                {
                    continue;
                }

                var hairMaterialName = baseHairMaterials[0].name;
                var variants = new List<Material> { baseHairMaterials[0] };
                foreach (var hairVariant in allHairVariants)
                {
                    if (hairVariant == null)
                    {
                        variants.Add(null);
                    }
                    else
                    {
                        variants.Add(FindClosestMaterial($"{hairMaterialName}{hairVariant}", "Hair/"));
                    }
                }
                for (int i = 0; i < variants.Count; i++)
                {
                    hair.SetMaterialVariant(i, variants[i] == null ? Array.Empty<Material>() : new[] { variants[i] });
                }
            }
        }

        // Save customization objects and make them addressables
        foreach ((var modelAddress, var so) in allCustomization)
        {
            totalCount++;
            var addressablePath = $"Assets/_Project/StaticAssets/_AddressedAssets/ScriptableObjects/{modelAddress}.asset";
            var guid = AssetDatabase.AssetPathToGUID(addressablePath);
            if (string.IsNullOrEmpty(guid) || overwrite)
            {
                AssetDatabase.CreateAsset(so, addressablePath);
                guid = AssetDatabase.AssetPathToGUID(addressablePath);
                var entry = settings.CreateOrMoveEntry(guid, g);
                entry.address = $"ScriptableObjects/{modelAddress}";
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, entry, true);
                modifiedCount++;
            }
        }

        Debug.Log($"{modifiedCount} customization assets out of {totalCount} updated.");
        if (modifiedCount > 0)
        {
            AssetDatabase.SaveAssets();
        }
    }

    private static Mesh FindClosestMesh(string variant)
    {
        var path = $"{Application.dataPath}/_Project/StaticAssets/FBXs/Character/CustomizationParts/";
        string[] files = Directory.GetFiles(path, "*.fbx", SearchOption.TopDirectoryOnly);

        var best = 9999;
        string bestFile = null;
        foreach (var file in files)
        {
            var formatedFile = file.Substring(file.LastIndexOf("/") + 1).Replace(".fbx","");
            var diff = Diff(variant, formatedFile);
            if (diff < best)
            {
                best = diff;
                bestFile = formatedFile;
            }
        }

        var assetPath = $"Assets/_Project/StaticAssets/FBXs/Character/CustomizationParts/{bestFile}.fbx";
        var go = (GameObject)AssetDatabase.LoadAssetAtPath(assetPath, typeof(GameObject));
        var mesh = go.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
        return mesh;
    }

    private static Material FindClosestMaterial(string variant, string subfolder = "")
    {
        var path = $"{Application.dataPath}/_Project/StaticAssets/Materials/Character/{subfolder}";
        string[] files = Directory.GetFiles(path, "*.mat", SearchOption.TopDirectoryOnly);

        var best = 9999;
        string bestFile = null;
        foreach (var file in files)
        {
            var formatedFile = file.Substring(file.LastIndexOf("/") + 1).Replace(".mat", "");
            var diff = Diff(variant, formatedFile);
            if (diff < best)
            {
                best = diff;
                bestFile = formatedFile;
            }
        }

        var assetPath = $"Assets/_Project/StaticAssets/Materials/Character/{subfolder}{bestFile}.mat";
        var mat = (Material)AssetDatabase.LoadAssetAtPath(assetPath, typeof(Material));
        return mat;
    }

    private static int Diff(string s, string t)
    {
        int n = s.Length;
        int m = t.Length;
        int[,] d = new int[n + 1, m + 1];

        // Step 1
        if (n == 0)
        {
            return m;
        }

        if (m == 0)
        {
            return n;
        }

        // Step 2
        for (int i = 0; i <= n; d[i, 0] = i++)
        {
        }

        for (int j = 0; j <= m; d[0, j] = j++)
        {
        }

        // Step 3
        for (int i = 1; i <= n; i++)
        {
            //Step 4
            for (int j = 1; j <= m; j++)
            {
                // Step 5
                int cost = (t[j - 1] == s[i - 1]) ? 0 : 1;

                // Step 6
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }
        // Step 7
        return d[n, m];
    }

    private static void CreateMaskPatternsObject(List<Collectible> entries, bool overwrite)
    {
        List<string> variants = new List<string>();
        foreach (var entry in entries)
        {
            if (entry.type == CollectibleType.MaskPattern)
            {
                while (variants.Count <= entry.variant)
                {
                    variants.Add(null);
                }
                var mat = entry.variantMaterial;
                variants[entry.variant] = mat;
            }
        }
        var maskPatterns = ScriptableObject.CreateInstance<VariantList>();
        maskPatterns.name = "MaskPatterns";
        maskPatterns.variants = new Material[variants.Count];
        for (int i=0; i<variants.Count; i++)
        {
            if (variants[i] != null)
            {
                maskPatterns.variants[i] = FindClosestMaterial(variants[i], "Masks/");
            }
        }

        var modelAddress = $"ScriptableObjects/Customization/MaskPatterns";
        totalCount++;
        Addressables.LoadResourceLocationsAsync(modelAddress, typeof(VariantList)).Completed += handle =>
        {
            if (!handle.IsValid() || overwrite)
            {
                // Create addressable scriptable object
                var settings = AddressableAssetSettingsDefaultObject.Settings;
                AddressableAssetGroup g = settings.FindGroup("Remote Assets");
                var addressablePath = $"Assets/_Project/StaticAssets/_AddressedAssets/{modelAddress}.asset";
                var guid = AssetDatabase.AssetPathToGUID(addressablePath);
                var addressableEntry = settings.CreateOrMoveEntry(guid, g);
                AssetDatabase.CreateAsset(maskPatterns, addressablePath);
                addressableEntry.address = modelAddress;
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, addressableEntry, true);
                modifiedCount++;
            }
            if (++processedCount == totalCount)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"{modifiedCount} customization assets out of {totalCount} updated.");
            }
        };
    }
}

#endif