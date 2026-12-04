using BitCraft.GameSystems.AssetManagement;
using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;

internal struct EquipmentEntry
{
    public string name;
    public GameObject gameObject;
}

internal struct ToolEntry
{
    public string name;
    public EquipmentMeshAndMaterials meshAndMaterials;
}

public class EquipmentRendering : MonoBehaviour
{
    // todo: replace by value in clothing.csv
    protected enum HairStyle
    {
        None,
        Full,
        Front,
        Bottom,
    }

    public BodyColor bodyColor;

    [SerializeField]
    private Transform _rigRoot;

    [SerializeField]
    private Transform _crownTransform;

    [SerializeField]
    private CharacterTransforms _characterTransforms;

    private Transform MainHand => _characterTransforms.MainHand;
    private EquipmentEntry _mainHandEquipment;

    public string _toolOverridePrefab = null;
    private bool _useToolOverride = false;
    private bool _updateToolOverride = false;
    private ToolEntry _toolOverride;
    private int _itemIdInHand;
    private int _meshIndexInHand;

    private Transform OffHand => _characterTransforms.OffHand;
    private EquipmentEntry _offHandEquipment;

    [SerializeField]
    private Transform _cargo;

    private EquipmentEntry _cargoEquipment;
    private string _cargoPrefab;


    [SerializeField]
    private GameObject baseHead;

    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("baseNeck")]
    private GameObject baseBelt;

    [SerializeField]
    private GameObject baseTorso;

    [SerializeField]
    private GameObject baseArms;

    [SerializeField]
    private GameObject baseLegs;

    [SerializeField]
    private GameObject baseFeet;

    [SerializeField]
    private GameObject _clothingList;

    [SerializeField]
    private SkinnedMeshRenderer toolRenderer;

    private GameObject ClothingList => _clothingList;

    private Dictionary<string, GameObject> _clothing = new Dictionary<string, GameObject>();
    private List<GameObject> _hairstyles = new List<GameObject>();
    private List<GameObject> _masks = new List<GameObject>();

    private Dictionary<CollectibleType, GameObject> _basemesh =
        new Dictionary<CollectibleType, GameObject>();

    public void SetWeaponOverride(bool enabled, WeaponDesc w, ulong entityId)
    {
        var playerState = PlayerState.Get(entityId);
        if (playerState != null)
        {
            if (!enabled)
            {
                if (_useToolOverride)
                {
                    _updateToolOverride = true;
                    _useToolOverride = false;
                    _itemIdInHand = 0;
                    RenderEquipment(playerState, VaultState.Get(entityId));
                }
            }
            else
            {
                string prefabAddressableKey = null;

                if (w != null)
                {
                    prefabAddressableKey = EquipmentDesc.Get(w.ItemId).HandEquipmentVisual.PrefabNames[0];
                }

                if ((_useToolOverride && _toolOverridePrefab != prefabAddressableKey) || !_useToolOverride)
                {
                    _toolOverridePrefab = prefabAddressableKey;
                    _useToolOverride = true;
                    _updateToolOverride = true;
                    _itemIdInHand = w?.ItemId ?? 0;
                    RenderEquipment(playerState, VaultState.Get(entityId));
                }
            }
        }
    }

    public void SetToolOverride(bool enabled, ToolDesc t, ulong entityId, int toolMeshIndex)
    {
        var playerState = PlayerState.Get(entityId);
        if (playerState != null)
        {
            if (!enabled)
            {
                if (_useToolOverride)
                {
                    _updateToolOverride = true;
                    _useToolOverride = false;
                    _itemIdInHand = 0;
                    RenderEquipment(playerState, VaultState.Get(entityId));
                }
            }
            else
            {
                string prefabAddressableKey = null;

                if (t != null)
                {
                    if (toolMeshIndex + 1 <= EquipmentDesc.Get(t.ItemId).HandEquipmentVisual.PrefabNames.Count)
                    {
                        prefabAddressableKey =
                            EquipmentDesc.Get(t.ItemId).HandEquipmentVisual.PrefabNames[toolMeshIndex];
                    }
                    else
                    {
                        Debug.LogError(
                            $"{ItemDesc.Get(t.ItemId).Name} has only {EquipmentDesc.Get(t.ItemId).HandEquipmentVisual.PrefabNames.Count} meshes and tried to access the {toolMeshIndex + 1} mesh");
                    }
                }

                if ((_useToolOverride && _toolOverridePrefab != prefabAddressableKey) || !_useToolOverride)
                {
                    _toolOverridePrefab = prefabAddressableKey;
                    _useToolOverride = true;
                    _updateToolOverride = true;
                    _itemIdInHand = t?.ItemId ?? 0;
                    _meshIndexInHand = toolMeshIndex;
                    RenderEquipment(playerState, VaultState.Get(entityId));
                }
            }
        }
    }

    private void InitClothing()
    {
        foreach (Transform clothing in ClothingList.transform)
        {
            var name = clothing.gameObject.name;
            if (VaultCollectible.DoesClothingMeshExist(name))
            {
                _clothing[name] = clothing.gameObject;
            }

            // Masks (this will likely change)
            if (name.Contains("mask_"))
            {
                _masks.Add(clothing.gameObject);
            }

            // Hair
            if (name.Contains("hairstyle_"))
            {
                _hairstyles.Add(clothing.gameObject);
            }
        }
    }

    private void InitBase()
    {
        if (baseHead != null)
        {
            _basemesh[CollectibleType.ClothesHead] = baseHead;
        }

        if (baseBelt != null)
        {
            _basemesh[CollectibleType.ClothesBelt] = baseBelt;
        }

        if (baseTorso != null)
        {
            _basemesh[CollectibleType.ClothesTorso] = baseTorso;
        }

        if (baseArms != null)
        {
            _basemesh[CollectibleType.ClothesArms] = baseArms;
        }

        if (baseLegs != null)
        {
            _basemesh[CollectibleType.ClothesLegs] = baseLegs;
        }

        if (baseFeet != null)
        {
            _basemesh[CollectibleType.ClothesFeet] = baseFeet;
        }
    }

    public void Init()
    {
        InitBase();
        InitClothing();
    }

    protected void HideAllClothing()
    {
        foreach (var clothing in _clothing.Values)
        {
            clothing.SetActive(false);
        }

        foreach (var basechar in _basemesh.Values)
        {
            basechar.SetActive(true);
        }
    }

    private void SetChildrenLayer(GameObject g, int layer)
    {
        g.layer = layer;
        var children = g.GetComponentsInChildren<Transform>(true);
        foreach (var t in children)
        {
            t.gameObject.layer = layer;
        }
    }

    public void UpdateToolInHand(ItemDesc oldItem, ItemDesc newItem, ulong entityId)
    {
        if (!_useToolOverride)
        {
            return;
        }

        if (oldItem.Id != _itemIdInHand)
        {
            return;
        }

        if (WeaponDesc.TryGet(newItem.Id, out var weapon))
        {
            SetWeaponOverride(true, weapon, entityId);
        }
        else
        {
            var tool = SpacetimeService.conn.Db.ToolDesc.ItemId.Filter(newItem.Id).FirstOrDefault();
            if (tool != null)
            {
                SetToolOverride(true, tool, entityId, _meshIndexInHand);
            }
        }
    }

    public virtual void RenderEquipment(PlayerState playerState, VaultState vault, Action increaseStack = null, Action decreaseStack = null)
    {
        if (playerState == null) return;

        RenderEquipment(playerState.EquipmentSlots.ToArray(), vault, playerState.CargoId, increaseStack, decreaseStack);
    }
    public virtual void RenderEquipment(EquipmentSlot[] equipmentSlots, VaultState vault, int cargoId, Action increaseStack = null, Action decreaseStack = null)
    {
        RenderEquipment(equipmentSlots, vault, null, cargoId, increaseStack, decreaseStack);
    }
    public virtual void RenderEquipment(EquipmentSlot[] equipmentSlots, VaultState vault, List<CollectibleDesc> overrides, int cargoId, Action increaseStack = null, Action decreaseStack = null)
    {
        FindEquippedCustomization(equipmentSlots, vault, overrides, out var activeCollectibles);
        RenderEquipment(activeCollectibles, cargoId, increaseStack, decreaseStack);
    }

    public virtual void RenderEquipment(Dictionary<CollectibleType, CollectibleDesc> activeCollectibles, int cargoId, Action increaseStack = null, Action decreaseStack = null)
    {
        if (_rigRoot == null)
        {
            // That player is being despawned.
            return;
        }

        CustomizationManager.InstantiateAvatar(activeCollectibles, _rigRoot, _crownTransform);

        var spawnLayer = gameObject.layer;

        /*
        bool mainHandHasEquipment = false;
        bool offHandHasEquipment = false;

        for (var i = 0; i != equipmentSlots.Length; ++i)
        {
            var slotContent = equipmentSlots[i];
            if (slotContent.ItemId > 0 && (EquipmentSlotType)i == slotContent.Primary)
            {
                var equipment = EquipmentDesc.Get(slotContent.ItemId);
                if (equipment.HandEquipmentVisual != null)
                {
                    if (_useToolOverride)
                    {
                        break;
                    }

                    mainHandHasEquipment |= equipment.HandEquipmentVisual.MainHand;
                    offHandHasEquipment |= !equipment.HandEquipmentVisual.MainHand;
                    var prefabName = equipment.HandEquipmentVisual.PrefabName;
                    var currentPrefab = equipment.HandEquipmentVisual.MainHand ? _mainHandEquipment.name : _offHandEquipment.name;

                    if (currentPrefab != prefabName)
                    {
                        increaseStack?.Invoke();
                        ulong playerEntity = playerState?.EntityId ?? 0;
                        int equipmentSlot = i;
                        int expectedItemId = slotContent.ItemId;
                        AddressableAssetsManager.LoadPrefab(prefabName, equipmentPrefab =>
                        {
                            if (playerEntity != 0)
                            {
                                //Make sure player didn't change equipment before it's loaded
                                var curState = PlayerState.TryGet(playerEntity);
                                if (curState == null)
                                {
                                    return;
                                }
                                var curSlotContent = playerState.EquipmentSlots[equipmentSlot];
                                if (curSlotContent.ItemId != expectedItemId)
                                {
                                    return;
                                }
                            }

                            if (equipment.HandEquipmentVisual.MainHand)
                            {
                                Destroy(_mainHandEquipment.gameObject);
                                _mainHandEquipment.gameObject = Instantiate(equipmentPrefab, MainHand, false);
                                _mainHandEquipment.name = prefabName;
                                SetChildrenLayer(_mainHandEquipment.gameObject, spawnLayer);
                            }
                            else
                            {
                                Destroy(_offHandEquipment.gameObject);
                                _offHandEquipment.gameObject = Instantiate(equipmentPrefab, OffHand, false);
                                _offHandEquipment.name = prefabName;
                                SetChildrenLayer(_offHandEquipment.gameObject, spawnLayer);
                            }
                            decreaseStack?.Invoke();
                        });
                    }
                }
            }
        }
        if (!mainHandHasEquipment && _mainHandEquipment.gameObject != null)
        {
            Destroy(_mainHandEquipment.gameObject);
            _mainHandEquipment.gameObject = null;
            _mainHandEquipment.name = "";
        }
        if (!offHandHasEquipment && _offHandEquipment.gameObject != null)
        {
            Destroy(_offHandEquipment.gameObject);
            _offHandEquipment.gameObject = null;
            _offHandEquipment.name = "";
        }
        */

        if (_updateToolOverride)
        {
            _updateToolOverride = false;
            if (!_useToolOverride ||
                (!string.IsNullOrEmpty(_toolOverride.name) && _toolOverride.name != _toolOverridePrefab))
            {
                // clear hands
                toolRenderer.sharedMesh = null;
                _toolOverride.meshAndMaterials = null;
                _toolOverride.name = "";
            }

            if (_useToolOverride)
            {
                // spawn correct tool
                increaseStack?.Invoke();
                if (_toolOverridePrefab == null)
                {
                    _toolOverride.meshAndMaterials = null;
                    _toolOverride.name = null;
                    decreaseStack?.Invoke();
                }
                else
                {
                    string expectedTool = _toolOverridePrefab;
                    _toolOverride.name =
                        expectedTool; // make sure we don't start the spawning twice if equipement is rendered before tool finishes loading
                    AddressableAssetsManager.LoadFromGuid<EquipmentMeshAndMaterials>(_toolOverridePrefab, meshAndMats =>
                    {
                        //Make sure player didn't change equipment before it's loaded
                        if (!_useToolOverride || _toolOverridePrefab != expectedTool)
                        {
                            return;
                        }

                        toolRenderer.sharedMesh = meshAndMats.mesh;
                        toolRenderer.sharedMaterials = meshAndMats.materials.ToArray();
                        _toolOverride.meshAndMaterials = meshAndMats;
                        _toolOverride.name = _toolOverridePrefab;

                        decreaseStack?.Invoke();
                    });
                }
            }
        }

        // Render cargo (temp: activate/deactivate default cargo object)
        if (cargoId > 0)
        {
            var cargoDesc = CargoDesc.Get(cargoId);
            if (cargoDesc.Name != _cargoEquipment.name)
            {
                DespawnCargo();
                increaseStack?.Invoke();
                _cargoPrefab = cargoDesc.CarriedModelAssetName;
                _cargoEquipment.name =
                    cargoDesc.Name; // make sure we don't start the spawning twice if equipement is rendered before cargo finishes loading
                AddressableAssetsManager.LoadPrefab(cargoDesc.CarriedModelAssetName, cargoPrefab =>
                {
                    //Make sure player didn't change cargo before it's loaded
                    if (cargoDesc.CarriedModelAssetName != _cargoPrefab)
                    {
                        return;
                    }

                    _cargoPrefab = null;
                    _cargoEquipment.gameObject = Instantiate(cargoPrefab, _cargo, false);
                    _cargoEquipment.name = cargoDesc.Name;
                    SetChildrenLayer(_cargoEquipment.gameObject, spawnLayer);
                    decreaseStack?.Invoke();
                });
            }
        }
        else if (cargoId == 0 && _cargoEquipment.gameObject != null)
        {
            DespawnCargo();
        }
    }

    string GetHairVariantString(string hairstyle, HairStyle style)
    {
        switch (style)
        {
            case HairStyle.None: return (hairstyle + "");
            case HairStyle.Full: return (hairstyle + "_FULL");
            case HairStyle.Bottom: return (hairstyle + "_BOTTOM");
            case HairStyle.Front: return (hairstyle + "_FRONT");
            default: return hairstyle;
        }
    }

    public void HandEquipmentSetActive(bool active)
    {
        if (_mainHandEquipment.gameObject != null)
        {
            _mainHandEquipment.gameObject.SetActive(active);
        }

        if (_offHandEquipment.gameObject != null)
        {
            _offHandEquipment.gameObject.SetActive(active);
        }
    }

    protected void DespawnCargo()
    {
        if (_cargoEquipment.gameObject != null)
        {
            // Hide the cargo first so it's inactive for the snapshot. Only destroying it will still show it in the render.
            _cargoEquipment.gameObject.SetActive(false);
            Destroy(_cargoEquipment.gameObject);
            _cargoEquipment.gameObject = null;
            _cargoEquipment.name = "";
        }

        _cargoPrefab = null;
    }

    protected void FindEquippedCustomization(EquipmentSlot[] equipmentSlots, VaultState vault, List<CollectibleDesc> overrides, out Dictionary<CollectibleType, CollectibleDesc> collectibles)
    {
        collectibles = new Dictionary<CollectibleType, CollectibleDesc>();

        if (overrides != null)
        {
            foreach (var desc in overrides)
            {
                collectibles[desc.CollectibleType] = desc;
            }
        }

        var activeCollectibles = vault.Collectibles.Where(c => c.Activated).ToArray();
        foreach (var col in activeCollectibles)
        {
            var colDesc = CollectibleDesc.Get(col.Id);
            collectibles.TryAdd(colDesc.CollectibleType, colDesc);
        }

        foreach (var equipmentSlot in equipmentSlots)
        {
            switch (equipmentSlot.Primary)
            {
                case EquipmentSlotType.HeadClothing:
                case EquipmentSlotType.TorsoClothing:
                case EquipmentSlotType.HandClothing:
                case EquipmentSlotType.BeltClothing:
                case EquipmentSlotType.LegClothing:
                case EquipmentSlotType.FeetClothing:
                    if (equipmentSlot.Item != null && CollectibleDesc.TryGetCollectibleFromItemDeed(equipmentSlot.Item.ItemId, out var collectibleDesc))
                    {
                        collectibles.TryAdd(collectibleDesc.CollectibleType, collectibleDesc);
                    }
                    break;
            }
        }
    }

    protected void EquipHairstyle(string hairAsset, string hairColorAsset, HairStyle style, Action increaseStack, Action decreaseStack)
    {
        // Equip the right Hair, factor in style
        var styled = GetHairVariantString(hairAsset, style);
        foreach (var hair in _hairstyles)
        {
            var activehair = hair.name == styled;
            hair.SetActive(activehair);
            if (activehair)
            {
                // Set Hair Color
                increaseStack?.Invoke();
                var hairColorAdress = "HairColor/" + hairAsset + hairColorAsset;
                AddressableAssetsManager.LoadMaterial(hairColorAdress, hairColor =>
                {
                    if (hairColor != null &&
                        hair != null) // it's possible the hair comes from another player that left the render range while the asset was loading
                    {
                        var renderer = hair.GetComponent<Renderer>();
                        if (renderer != null)
                        {
                            renderer.material = hairColor;
                        }
                    }

                    decreaseStack?.Invoke();
                });
            }
        }
    }

    protected void EquipMask(string maskAsset, string maskPatternAsset, Action increaseStack, Action decreaseStack)
    {
        foreach (var mask in _masks)
        {
            var activeMask = mask.name == maskAsset;
            mask.SetActive(activeMask);
            if (activeMask)
            {
                // Set Mask Pattern (Facepaint, Eyecolor)
                increaseStack?.Invoke();
                AddressableAssetsManager.LoadMaterial(maskPatternAsset, maskPattern =>
                {
                    if (mask != null)
                    {
                        mask.GetComponent<Renderer>().material = maskPattern;
                    }

                    decreaseStack?.Invoke();
                });
            }
        }
    }

    protected void EquipBodyColor(string bodyColorAddress, Action increaseStack, Action decreaseStack)
    {
        AddressableAssetsManager.LoadScriptableObject<BodyColorDefinition>(bodyColorAddress, bodyColorDef =>
        {
            if (bodyColorDef.BodyColor != null)
            {
                bodyColor.SetBodyColor(bodyColorDef.BodyColor);
                bodyColor.UpdateCharacterColor();
            }

            decreaseStack?.Invoke();
        });
    }

    public void UpdateInvisibilityStatus(bool invisible)
    {
        _rigRoot.GetComponentsInChildren<Renderer>(true).ToList().ForEach(r => r.gameObject.SetActive(!invisible));
        _crownTransform.GetComponent<CrownEffects>().SetVisible(!invisible);
    }
}