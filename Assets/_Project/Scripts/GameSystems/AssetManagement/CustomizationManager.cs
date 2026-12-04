using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.GameSystems.AssetManagement
{
    public static class CustomizationManager
    {
        private static Dictionary<int, ScriptableObject> Parts = new Dictionary<int, ScriptableObject>();
        private static Dictionary<CollectibleType, ScriptableObject> DefaultParts = new Dictionary<CollectibleType, ScriptableObject>();
        private static VariantList MaskPatternsList;
        private static Dictionary<int, VariantList> BodyColors = new Dictionary<int, VariantList>();

        // TODO: Make sure we don't load multiple instances of the same scriptable object

        private static int totalAssetCount = 0;
        private static int loadedAssetCount = 0;

        public static void LoadAssets(Action done)
        {
            var bodyParts = new List<CollectibleDesc>();

            foreach (var collectible in CollectibleDesc.Enumerator)
            {
                switch (collectible.CollectibleType)
                {
                    case CollectibleType.Hair:
                    case CollectibleType.FacialHair:
                    case CollectibleType.Mask:
                    case CollectibleType.FaceAccessory:
                    case CollectibleType.ClothesHead:
                    case CollectibleType.ClothesTorso:
                    case CollectibleType.ClothesLegs:
                    case CollectibleType.ClothesFeet:
                    case CollectibleType.ClothesArms:
                    case CollectibleType.ClothesBelt:
                    case CollectibleType.ClothesCape:
                    case CollectibleType.BodyColor:
                    case CollectibleType.Crown:
                        bodyParts.Add(collectible);
                        break;
                }
            }

            loadedAssetCount = 0;
            totalAssetCount = bodyParts.Count + 7;       // 6 matches the amount of default meshes below + 1 for the mask patterns

            // Default character parts (pieces for which we need a visible mesh when nothing is equipped)
            AddressableAssetsManager.LoadScriptableObject<BodyPart>("Customization/Arms/Default",
                so => AssignDefault(CollectibleType.ClothesArms, so, done));
            AddressableAssetsManager.LoadScriptableObject<BodyPart>("Customization/Head/Default",
                so => AssignDefault(CollectibleType.ClothesHead, so, done));
            AddressableAssetsManager.LoadScriptableObject<BodyPart>("Customization/Feet/Default",
                so => AssignDefault(CollectibleType.ClothesFeet, so, done));
            AddressableAssetsManager.LoadScriptableObject<BodyPart>("Customization/Legs/Default",
                so => AssignDefault(CollectibleType.ClothesLegs, so, done));
            AddressableAssetsManager.LoadScriptableObject<BodyPart>("Customization/Torso/Default",
                so => AssignDefault(CollectibleType.ClothesTorso, so, done));
            AddressableAssetsManager.LoadScriptableObject<AttachmentPart>("Customization/Mask/Default",
                so => AssignDefault(CollectibleType.Mask, so, done));
            AddressableAssetsManager.LoadScriptableObject<VariantList>("Customization/MaskPatterns",
                so => AssignMaskPatterns(so, done));

            // Populate parts dictionaries
            foreach (var collectible in bodyParts)
            {
                var path = $"{ModelPrefix(collectible.CollectibleType)}{collectible.ModelAssetName}";
                switch (collectible.CollectibleType)
                {
                    case CollectibleType.Hair:
                        AddressableAssetsManager.LoadScriptableObject<HairPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.FacialHair:
                        AddressableAssetsManager.LoadScriptableObject<AttachmentPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.Mask:
                        AddressableAssetsManager.LoadScriptableObject<AttachmentPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.FaceAccessory:
                        AddressableAssetsManager.LoadScriptableObject<AttachmentPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.ClothesHead:
                        AddressableAssetsManager.LoadScriptableObject<BodyPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.ClothesTorso:
                        AddressableAssetsManager.LoadScriptableObject<BodyPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.ClothesLegs:
                        AddressableAssetsManager.LoadScriptableObject<BodyPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.ClothesFeet:
                        AddressableAssetsManager.LoadScriptableObject<BodyPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.ClothesArms:
                        AddressableAssetsManager.LoadScriptableObject<BodyPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.ClothesBelt:
                        AddressableAssetsManager.LoadScriptableObject<AttachmentPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.ClothesCape:
                        AddressableAssetsManager.LoadScriptableObject<AttachmentPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                    case CollectibleType.BodyColor:
                        AddressableAssetsManager.LoadScriptableObject<VariantList>(path, colors => AssignBodyColors(collectible.Id, colors, done));
                        break;
                    case CollectibleType.Crown:
                        AddressableAssetsManager.LoadScriptableObject<AttachmentPart>(path, part => AssignPart(collectible.Id, part, done, path, collectible.Name));
                        break;
                }
            }
        }

        private static void AssignDefault(CollectibleType type, ScriptableObject so, Action done)
        {
            DefaultParts[type] = so;
            if (++loadedAssetCount == totalAssetCount)
            {
                done();
            }
        }

        private static void AssignMaskPatterns(VariantList so, Action done)
        {
            MaskPatternsList = so;
            if (++loadedAssetCount == totalAssetCount)
            {
                done();
            }
        }

        private static void AssignPart(int id, ScriptableObject so, Action done, string path, string collectibleName)
        {
            if (so == null)
            {
                Debug.LogError($"Customization Part for collectible {collectibleName} and path {path} is not in addressables.");
                if (++loadedAssetCount == totalAssetCount)
                {
                    done();
                }
                return;
            }

            Parts[id] = so;
            if (++loadedAssetCount == totalAssetCount)
            {
                done();
            }
        }

        private static void AssignBodyColors(int id, ScriptableObject so, Action done)
        {
            if (so == null)
            {
                Debug.LogError($"BodyColors scriptable object for collectible id {id} is not in addressables.");
                if (++loadedAssetCount == totalAssetCount)
                {
                    done();
                }
                return;
            }

            BodyColors[id] = (VariantList)so;
            if (++loadedAssetCount == totalAssetCount)
            {
                done();
            }
        }

        private static bool GetBodyColor(Dictionary<CollectibleType, CollectibleDesc> activeCollectibles, out Material mat, out Color color, out string colorString)
        {
            color = Color.clear;
            mat = null;
            colorString = null;
            if (!activeCollectibles.TryGetValue(CollectibleType.BodyColor, out var colorCollectible))
            {
                Debug.LogError("Could not find an active body color");
                return false;
            }
            if (!BodyColors.TryGetValue(colorCollectible.Id, out var bodyColors))
            {
                Debug.LogError($"Body Color for collectible id {colorCollectible.Id} is not in addressables.");
                return false;
            }
            var variant = colorCollectible.Variant;
            if (!ColorUtility.TryParseHtmlString(colorCollectible.Color, out color))
            {
                Debug.LogError($"Bad color format {colorCollectible.Color} for collectible id {colorCollectible.Id}");
            }
            colorString = colorCollectible.Color;
            mat = bodyColors.GetMaterial(variant);
            return true;
        }

        private static ScriptableObject GetPart(CollectibleType type, Dictionary<CollectibleType, CollectibleDesc> activeCollectibles, out int variant, out string color, out string emission)
        {
            variant = 0;
            color = null;
            emission = null;

            if (!activeCollectibles.TryGetValue(type, out var collectible))
            {
                if (DefaultParts.TryGetValue(type, out var defaultPart))
                {
                    return defaultPart;
                }
                return null;
            }
            variant = collectible.Variant;
            color = collectible.Color;
            emission = collectible.Emission;

            if (!Parts.TryGetValue(collectible.Id, out var part))
            {
                Debug.LogError($"Customization Part for collectible id {collectible.Id} is not in addressables.");
                return null;
            }

            return part;
        }

        public static void InstantiateAvatar(VaultState vault, Transform root, Transform crownRoot)
        {
            FindEquippedCustomization(vault, out var activeCollectibles);
            InstantiateAvatar(activeCollectibles, root, crownRoot);
        }

        public static void InstantiateAvatar(Dictionary<CollectibleType, CollectibleDesc> activeCollectibles, Transform root, Transform crownRoot)
        {
            // Find Skin Color
            if (!activeCollectibles.TryGetValue(CollectibleType.BodyColor, out var bodyColorCollectible))
            {
                return;
            }

            if (!GetBodyColor(activeCollectibles, out var bodyMaterial, out var bodyColor, out var bodyColorString))
            {
                return;
            }

            // Find Hair masked, based on equipped hat
            var hairMask = ClothingMask.None;
            if (activeCollectibles.TryGetValue(CollectibleType.ClothesHead, out var hatCollectible))
            {
                var parentId = hatCollectible.Id;
                // Find hair mask based on the variant 0
                if (hatCollectible.Variant != 0)
                {
                    var original = SpacetimeService.conn.Db.CollectibleDesc.Iter().Where(cd => cd.ModelAssetName == hatCollectible.ModelAssetName && cd.Variant == 0).FirstOrDefault();
                    if (original != null)
                    {
                        parentId = original.Id;
                    }
                }
                hairMask = ClothingDesc.Get(hatCollectible.Id)?.Mask ?? ClothingMask.None;
            }

            SkinnedMeshRenderer r;
            string color, emission;
            int variant;

            // Hair (based on hair and hair color collectibles as well as hat's hair mask)
            var hairPart = (HairPart)GetPart(CollectibleType.Hair, activeCollectibles, out variant, out color, out emission);
            if (hairPart != null)
            {
                r = root.Find("hairstyle_01").GetComponent<SkinnedMeshRenderer>();
                hairPart.SetMesh(r, hairMask, variant);
                // The hair color collectible is a special case that overrides the variant/color/emission base values but stay within the local variant list
                if (activeCollectibles.TryGetValue(CollectibleType.HairColor, out var hairColorCollectible))
                {
                    hairPart.SetVariant(r, hairColorCollectible.Variant);
                    hairPart.SetVariantColor(r, hairColorCollectible.Color, hairColorCollectible.Emission);
                }
                else
                {
                    hairPart.SetVariantColor(r, color, emission);
                }
            }

            // Single-variant facial hair follows the active hair color collectible; multi-variant accessories retain their own materials.
            r = GetOrCreateFacialHairRenderer(root);
            if (r != null)
            {
                var facialHairPart = GetPart(CollectibleType.FacialHair, activeCollectibles, out variant, out color, out emission) as AttachmentPart;
                if (facialHairPart != null)
                {
                    var inheritsHairColor = facialHairPart.materialVariants?.Length == 1;
                    var hasHairColor = activeCollectibles.TryGetValue(CollectibleType.HairColor, out var hairColorCollectible);
                    var useHairColor = inheritsHairColor && hasHairColor;

                    if (facialHairPart is BodyPart facialHairBodyPart)
                    {
                        facialHairBodyPart.SetMesh(r, bodyMaterial, variant);
                    }
                    else
                    {
                        facialHairPart.SetMesh(r, variant);
                    }

                    if (useHairColor)
                    {
                        facialHairPart.SetVariant(r, hairColorCollectible.Variant);
                        facialHairPart.SetVariantColor(r, hairColorCollectible.Color, hairColorCollectible.Emission);
                    }
                    else
                    {
                        facialHairPart.SetVariantColor(r, color, emission);
                    }

                    if (facialHairPart is BodyPart bodyPartWithSkin)
                    {
                        bodyPartWithSkin.SetSkin(r, bodyMaterial, bodyColor);
                    }
                }
                else
                {
                    r.sharedMesh = null;
                }
            }

            // Mask (based on mask and mask patterns collectibles)
            var maskPart = (AttachmentPart)GetPart(CollectibleType.Mask, activeCollectibles, out variant, out color, out emission);
            r = root.Find("Mask_01").GetComponent<SkinnedMeshRenderer>();
            maskPart.SetMesh(r, variant);
            // The mask pattern collectible is a special case that overrides the material from a value outside the mask variants
            if (activeCollectibles.TryGetValue(CollectibleType.MaskPattern, out var maskPatternCollectible))
            {
                maskPart.OverrideMaterial(r, MaskPatternsList.GetMaterial(maskPatternCollectible.Variant));
                maskPart.SetVariantColor(r, bodyColorString, maskPatternCollectible.Emission);
            }
            else
            {
                maskPart.SetVariantColor(r, bodyColorString, emission);
            }

            // Face accessory
            r = GetOrCreateFaceAccessoryRenderer(root);
            if (r != null)
            {
                var faceAccessoryPart = GetPart(CollectibleType.FaceAccessory, activeCollectibles, out variant, out color, out emission);
                if (faceAccessoryPart != null)
                {
                    if (faceAccessoryPart is BodyPart faceAccessoryBodyPart)
                    {
                        faceAccessoryBodyPart.SetMesh(r, bodyMaterial, variant);
                        faceAccessoryBodyPart.SetVariantColor(r, color, emission);
                        faceAccessoryBodyPart.SetSkin(r, bodyMaterial, bodyColor);
                    }
                    else if (faceAccessoryPart is AttachmentPart faceAccessoryAttachmentPart)
                    {
                        faceAccessoryAttachmentPart.SetMesh(r, variant);
                        faceAccessoryAttachmentPart.SetVariantColor(r, color, emission);
                    }
                }
                else
                {
                    r.sharedMesh = null;
                }
            }

            // Build default body parts
            BuildPart(CollectibleType.ClothesHead, "Body_Default_Head", root, activeCollectibles, bodyMaterial, bodyColor);
            BuildPart(CollectibleType.ClothesTorso, "Body_Default_Torso", root, activeCollectibles, bodyMaterial, bodyColor);
            BuildPart(CollectibleType.ClothesLegs, "Body_Default_Legs", root, activeCollectibles, bodyMaterial, bodyColor);
            BuildPart(CollectibleType.ClothesFeet, "Body_Default_Feet", root, activeCollectibles, bodyMaterial, bodyColor);
            BuildPart(CollectibleType.ClothesArms, "Body_Default_Arms", root, activeCollectibles, bodyMaterial, bodyColor);

            // Belt
            r = root.Find("Belt_BasicA").GetComponent<SkinnedMeshRenderer>();
            var beltPart = (AttachmentPart)GetPart(CollectibleType.ClothesBelt, activeCollectibles, out variant, out color, out emission);
            if (beltPart != null)
            {
                beltPart.SetMesh(r, variant);
                beltPart.SetVariantColor(r, color, emission);
            }
            else
            {
                r.sharedMesh = null;
            }

            // Cape
            r = root.Find("Cape_BasicA").GetComponent<SkinnedMeshRenderer>();
            var capePart = (AttachmentPart)GetPart(CollectibleType.ClothesCape, activeCollectibles, out variant, out color, out emission);
            if (capePart != null)
            {
                capePart.SetMesh(r, variant);
                capePart.SetVariantColor(r, color, emission);
                if (r.TryGetComponent<EmpireEmblem>(out var empireEmblem))
                {
                    empireEmblem.Init();
                }
            }
            else
            {
                r.sharedMesh = null;
            }

            // Crown
            if (crownRoot != null)
            {
                var crownPart = (AttachmentPart)GetPart(CollectibleType.Crown, activeCollectibles, out variant, out color, out emission);
                if (crownPart != null)
                {
                    var crown = crownRoot.GetComponent<MeshRenderer>();
                    crownPart.SetMesh(crown, variant);
                    crownPart.SetVariantColor(crown, color, emission);
                }
                else
                {
                    var crown = crownRoot.GetComponent<MeshFilter>();
                    crown.sharedMesh = null;
                }
            }
        }

        private static void BuildPart(CollectibleType collectibleType, string transformName, Transform root, Dictionary<CollectibleType, CollectibleDesc> activeCollectibles, Material skinMat, Color skinColor)
        {
            var part = (BodyPart)GetPart(collectibleType, activeCollectibles, out var variant, out var color, out var emission);
            var r = root.Find(transformName).GetComponent<SkinnedMeshRenderer>();
            part.SetMesh(r, skinMat, variant);
            part.SetVariantColor(r, color, emission);
            part.SetSkin(r, skinMat, skinColor);
        }

        private static void FindEquippedCustomization(VaultState vault, out Dictionary<CollectibleType, CollectibleDesc> collectibles)
        {
            collectibles = new Dictionary<CollectibleType, CollectibleDesc>();
            var activeCollectibles = vault.Collectibles.Where(c => c.Activated);
            foreach (var col in activeCollectibles)
            {
                var colDesc = CollectibleDesc.Get(col.Id);
                collectibles[colDesc.CollectibleType] = colDesc;
            }
        }

        private static Dictionary<CollectibleType, string> prefixDictionary = null;
        public static string ModelPrefix(CollectibleType collectibleType)
        {
            if (prefixDictionary == null)
            {
                prefixDictionary = new Dictionary<CollectibleType, string>();
                prefixDictionary[CollectibleType.ClothesArms] = "Customization/Arms/";
                prefixDictionary[CollectibleType.ClothesFeet] = "Customization/Feet/";
                prefixDictionary[CollectibleType.ClothesHead] = "Customization/Head/";
                prefixDictionary[CollectibleType.ClothesLegs] = "Customization/Legs/";
                prefixDictionary[CollectibleType.ClothesTorso] = "Customization/Torso/";
                prefixDictionary[CollectibleType.Hair] = "Customization/Hair/";
                prefixDictionary[CollectibleType.FacialHair] = "Customization/FacialHair/";
                prefixDictionary[CollectibleType.Mask] = "Customization/Mask/";
                prefixDictionary[CollectibleType.FaceAccessory] = "Customization/FaceAccessory/";
                prefixDictionary[CollectibleType.ClothesBelt] = "Customization/Belt/";
                prefixDictionary[CollectibleType.ClothesCape] = "Customization/Cape/";
                prefixDictionary[CollectibleType.BodyColor] = "Customization/BodyColor/";
                prefixDictionary[CollectibleType.Crown] = "Customization/Crown/";
            }
            if (!prefixDictionary.TryGetValue(collectibleType, out var prefix))
            {
                return "";
            }
            return prefix;
        }

        private static SkinnedMeshRenderer GetOrCreateFaceAccessoryRenderer(Transform root)
        {
            var existing = root.Find("FaceAccessory_01");
            if (existing != null)
            {
                return existing.GetComponent<SkinnedMeshRenderer>();
            }

            var maskRenderer = root.Find("Mask_01")?.GetComponent<SkinnedMeshRenderer>();
            if (maskRenderer == null)
            {
                Debug.LogError("Could not find Mask_01 renderer to create face accessory anchor.");
                return null;
            }

            var go = new GameObject("FaceAccessory_01");
            go.layer = maskRenderer.gameObject.layer;
            go.transform.SetParent(maskRenderer.transform.parent, false);
            go.transform.SetSiblingIndex(maskRenderer.transform.GetSiblingIndex() + 1);

            var renderer = go.AddComponent<SkinnedMeshRenderer>();
            renderer.rootBone = maskRenderer.rootBone;
            renderer.bones = maskRenderer.bones;
            renderer.localBounds = maskRenderer.localBounds;
            renderer.updateWhenOffscreen = maskRenderer.updateWhenOffscreen;
            renderer.shadowCastingMode = maskRenderer.shadowCastingMode;
            renderer.receiveShadows = maskRenderer.receiveShadows;
            renderer.lightProbeUsage = maskRenderer.lightProbeUsage;
            renderer.reflectionProbeUsage = maskRenderer.reflectionProbeUsage;
            renderer.allowOcclusionWhenDynamic = maskRenderer.allowOcclusionWhenDynamic;

            return renderer;
        }

        private static SkinnedMeshRenderer GetOrCreateFacialHairRenderer(Transform root)
        {
            var existing = root.Find("FacialHair_01");
            if (existing != null)
            {
                return existing.GetComponent<SkinnedMeshRenderer>();
            }

            var maskRenderer = root.Find("Mask_01")?.GetComponent<SkinnedMeshRenderer>();
            if (maskRenderer == null)
            {
                Debug.LogError("Could not find Mask_01 renderer to create facial hair anchor.");
                return null;
            }

            var go = new GameObject("FacialHair_01");
            go.layer = maskRenderer.gameObject.layer;
            go.transform.SetParent(maskRenderer.transform.parent, false);
            go.transform.SetSiblingIndex(maskRenderer.transform.GetSiblingIndex() + 1);

            var renderer = go.AddComponent<SkinnedMeshRenderer>();
            renderer.rootBone = maskRenderer.rootBone;
            renderer.bones = maskRenderer.bones;
            renderer.localBounds = maskRenderer.localBounds;
            renderer.updateWhenOffscreen = maskRenderer.updateWhenOffscreen;
            renderer.shadowCastingMode = maskRenderer.shadowCastingMode;
            renderer.receiveShadows = maskRenderer.receiveShadows;
            renderer.lightProbeUsage = maskRenderer.lightProbeUsage;
            renderer.reflectionProbeUsage = maskRenderer.reflectionProbeUsage;
            renderer.allowOcclusionWhenDynamic = maskRenderer.allowOcclusionWhenDynamic;

            return renderer;
        }
    }
}
