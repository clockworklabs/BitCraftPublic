using System;
using UnityEngine;
using BitCraft.Spacetime;
using System.Collections.Generic;
using BitCraft;
using SpacetimeDB;
using BitCraft.StaticData;
using BitCraft.VFX;
using BitCraft.VFX.Emitters;
using System.Linq;
using System.Collections;
using Sirenix.OdinInspector;

public class PetEntity : MonoBehaviour
{
    public static Dictionary<ulong, PetEntity> AllPets = new Dictionary<ulong, PetEntity>(30);

    public Player Owner { get; private set; }
    public ulong OwnerEntityId { get; private set; }

    [field: SerializeField]
    public int DespawnDistance { get; private set; }

    [SerializeField]
    private GameObject petModel;

    [SerializeField]
    private VfxReference spawnVfx;

    [SerializeField]
    private float spawnVfxScale;

    private SmallHexTile ownerLastKnownLocation;
    private List<Renderer> renderers;

    public event Action<Player> OnInit;
    public event Action OnSpawn;
    public event Action OnDespawn;

    private Animator animator;

    public void Init(Player owner)
    {
        Owner = owner;
        OwnerEntityId = owner.EntityId;
        animator = GetComponentInChildren<Animator>(true);

        OnInit?.Invoke(owner);

        if (!Spawn())
        {
            petModel.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
    }

    private void OnDisable()
    {
        FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
    }

    private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
    {
        transform.position += offsetDelta;
    }

    private bool Spawn()
    {
        var (playerElevation, playerWaterLevel) = TerrainChunks.GetElevationAndWaterLevelShort(Owner.LargeHexTileCoordinates);
        if (playerWaterLevel >= playerElevation)
        {
            return false;
        }

        var possibleCoordinates = HexCoordinates.CoordinatesInRadiusMinMax(Owner.SmallHexTileCoordinates.Coordinates, 1, 1).ToList();
        SmallHexTile spawnCoordinates = default;
        int spawnElevation = 0;
        while (possibleCoordinates.Count > 0)
        {
            int i = UnityEngine.Random.Range(0, possibleCoordinates.Count);
            var coord = possibleCoordinates[i];
            var tile = new SmallHexTile(coord);
            var (elevation, waterLevel) = TerrainChunks.GetElevationAndWaterLevelShort(tile.ParentLargeTile);
            if (Mathf.Abs(playerElevation - elevation) > 4)
            {
                possibleCoordinates.RemoveAt(i);
                continue;
            }
            if (FootprintTileState.TryGetFootprintsOnLocation(tile, out var footprints))
            {
                if (footprints.Any(f => f.FootprintType == FootprintType.Hitbox))
                {
                    possibleCoordinates.RemoveAt(i);
                    continue;
                }
            }
            spawnElevation = elevation;
            spawnCoordinates = tile;
            break;
        }

        if (possibleCoordinates.Count == 0)
        {
            return false;
        }

        petModel.SetActive(true);
        transform.position = spawnCoordinates.ToCenterPosition(spawnElevation);
        Vector3 delta = Owner.transform.position - transform.position;
        transform.forward = new Vector3(delta.x, 0, delta.z);
        Vfx.PlayOneShot(spawnVfx, transform.position, Quaternion.identity, Vector3.one * spawnVfxScale, gameObject);
        if (AllPets.TryGetValue(OwnerEntityId, out var existingPet) && existingPet != null && existingPet != this)
        {
            existingPet.Store();
        }
        AllPets[OwnerEntityId] = this;
        OnSpawn?.Invoke();

        return true;
    }

    public void Despawn()
    {
        if (!petModel.gameObject.activeSelf)
        {
            return;
        }

        Vfx.PlayOneShot(spawnVfx, transform.position, transform.rotation, Vector3.one * spawnVfxScale, gameObject);
        petModel.gameObject.SetActive(false);
        if (AllPets.TryGetValue(OwnerEntityId, out var pet) && pet == this)
        {
            AllPets.Remove(OwnerEntityId);
        }
        OnDespawn?.Invoke();
    }

    public void Store()
    {
        Despawn();
        StartCoroutine(LateDestroy());
        enabled = false;
    }

    IEnumerator LateDestroy()
    {
        yield return null;
        Destroy(gameObject);
    }

    private void Update()
    {
        // My owner disappeared - good bye cruel world!
        if (Owner == null || MobileEntityState.Get(OwnerEntityId) == null)
        {
            Store();
            return;
        }

        if (animator != null)   // Star Shards have no animator
        {
            animator.enabled = Owner.Animator.Animator.enabled;
        }

        bool ownerChangedTile = Owner.SmallHexTileCoordinates != ownerLastKnownLocation;
        if (ownerChangedTile)
        {
            ownerLastKnownLocation = Owner.SmallHexTileCoordinates;

            if (!petModel.gameObject.activeSelf)
            {
                Spawn();
            }
        }
    }

    [field: SerializeField]
    public bool AreRenderersEnabled { get; private set; } = true;
    public void ToggleRenderers(bool isEnable)
    {
        if (AreRenderersEnabled == isEnable) { return; }

        AreRenderersEnabled = isEnable;
        if (renderers == null)
        {
            renderers = new List<Renderer>();
            renderers.AddRange(GetComponentsInChildren<MeshRenderer>(true));
            renderers.AddRange(GetComponentsInChildren<SkinnedMeshRenderer>(true));
        }
        foreach (var renderer in renderers)
        {
            renderer.enabled = isEnable;
        }
    }
}