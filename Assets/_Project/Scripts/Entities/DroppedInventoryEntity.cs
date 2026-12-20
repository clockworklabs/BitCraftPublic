using System.Collections.Generic;
using UnityEngine;
using BitCraft;
using BitCraft.Spacetime;
using System.Linq;
using BitCraft.UI.Randy;
using BitCraft.GameSystems.AssetManagement;

public class DroppedInventoryEntity : MonoBehaviour, IOutline, IEntity, IWorldSpaceTooltipProvider
{
    private ulong _entityId;
    public ulong EntityId => _entityId;
    public bool OutlineRendersThroughGeometry => false;
    private Renderer[] _renderers;

    [SerializeField]
    private GameObject defaultModel;

    [SerializeField]
    private GameObject cargoOverride;

    private string cargoOverrideModel;

    public bool IsOwner()
    {
        var ownerEntityId = DroppedInventoryState.Get(EntityId).OwnerEntityId;
        return ownerEntityId == Player.LocalEntityId;
    }


    public bool CanInteractWith()
    {
        var ownerEntityId = DroppedInventoryState.Get(EntityId).OwnerEntityId;
        return ownerEntityId == 0 || ownerEntityId == Player.LocalEntityId;
    }

    public void Init(ulong entityId)
    {
        _entityId = entityId;
        Render();
        defaultModel.SetActive(false);
        UpdateVisibility();
        _renderers = GetComponentsInChildren<Renderer>(true);

        SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate += DroppedInventoryState_OnUpdate;
    }

    void OnDestroy()
    {
        SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate -= DroppedInventoryState_OnUpdate;
    }

    void UpdateVisibility()
    {
        var droppedInventory = DroppedInventoryState.Get(EntityId);
        var newCargoModel = droppedInventory.GetCargoModel();
        if (newCargoModel != cargoOverrideModel)
        {
            cargoOverrideModel = newCargoModel;
            if (cargoOverride != null)
            {
                Destroy(cargoOverride);
            }

            if (!string.IsNullOrEmpty(cargoOverrideModel))
            {
                AddressableAssetsManager.LoadPrefab(cargoOverrideModel, prefab =>
                {
                    if (prefab == null || this == null || defaultModel == null) { return; }
                    cargoOverride = Instantiate(prefab);
                    cargoOverride.transform.SetParent(transform, false);
                    cargoOverride.transform.localPosition = defaultModel.transform.localPosition;

                    // This is horrible. We will need to have enemy-cargo-specific models
                    var enemyEntity = cargoOverride.GetComponent<EnemyEntity>();
                    if (enemyEntity != null)
                    {
                        enemyEntity.enabled = false;
                        var speedoMeter = cargoOverride.GetComponent<EnemyAnimationSpeedometer>();
                        speedoMeter.enabled = false;
                    }

                    defaultModel.SetActive(false);
                    cargoOverride.SetActive(true);
                    _renderers = GetComponentsInChildren<Renderer>(true);
                });
            }
            else
            {
                defaultModel.SetActive(true);
            }
        }
        defaultModel.SetActive(string.IsNullOrEmpty(newCargoModel));
        gameObject.SetActive(droppedInventory.OwnerEntityId == 0 || droppedInventory.OwnerEntityId == Player.LocalEntityId);
    }


    private void DroppedInventoryState_OnUpdate(EventContext dbEvent, DroppedInventoryState oldValue, DroppedInventoryState newValue)
    {
        if (newValue.EntityId != EntityId)
        {
            return;
        }

        UpdateVisibility();
    }

    public void Render()
    {
        transform.position = TerrainChunks.Position(LocationState.Get(_entityId).SmallHexTileCoordinates);
    }

    public Renderer[] GetRenderers()
    {
        return _renderers;
    }

    #region Tooltip
    public int WorldSpaceTooltip_Priority => 10;

    public Vector3 WorldSpaceTooltip_Position => transform.position;
    public bool WorldSpaceTooltip_CanBeGrouped => true;
    public bool WorldSpaceTooltip_IsYourObject => false;

    public bool WorldSpaceTooltip_ShouldUpdateText() => WorldSpaceTooltipManager.UpdateFlag1Sec;

    public string WorldSpaceTooltip_GetText()
    {
        var ip = DroppedInventoryState.Get(_entityId);
        return $"Dropped Inventory ({{0}}) - {{1}}|~{ip.Inventory().Pockets.Sum(i => i.Contents?.Quantity)}|~{TimeFormat.Short(ip.SecondsLeft())}";
    }

    private void OnEnable()
    {
        WorldSpaceTooltipManager.OnTooltipProviderSpawned(this);
    }

    private void OnDisable()
    {
        WorldSpaceTooltipManager.OnTooltipProviderDestroyed(this);
    }
    #endregion
}