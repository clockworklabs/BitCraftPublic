using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BitCraft.Spacetime;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CharacterPreview : Preview
    {
        [SerializeField]
        private Vector3 _cameraPosition = new Vector3(150, 150);
        private Vector3 CameraPosition => _cameraPosition;
        [SerializeField]
        private Vector3 _cameraLookAt = new Vector3(150, 150);
        private Vector3 CameraLookAt => _cameraLookAt;
        [SerializeField]
        private Vector2Int _textureSize = new Vector2Int(150, 150);
        private Vector2Int TextureSize => _textureSize;
        [SerializeField]
        private bool _renderEveryFrame = true;
        private bool RenderEveryFrame => _renderEveryFrame;

        [SerializeField]
        private EquipmentRendering _equipmentRendering;
        private EquipmentRendering EquipmentRendering => _equipmentRendering;

        private PlayerState PlayerState { get; set; }
        private VaultState VaultState { get; set; }

        private List<CollectibleDesc> Overrides { get; } = new();

        private int _spawnStackCount;

        private void Start()
        {
            SpacetimeService.conn.Db.PlayerState.OnUpdate += PlayerState_OnUpdate;
            SpacetimeService.conn.Db.VaultState.OnUpdate += VaultState_OnUpdate;
            SpacetimeService.conn.Db.EquipmentState.OnUpdate += EquipmentState_OnUpdate;
            SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
        }

        private void OnDisable()
        {
            SpacetimeService.conn.Db.PlayerState.OnUpdate -= PlayerState_OnUpdate;
            SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultState_OnUpdate;
            SpacetimeService.conn.Db.EquipmentState.OnUpdate -= EquipmentState_OnUpdate;
            SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
        }

        public void Init(ulong entityId)
        {
            EquipmentRendering.Init();

            base.Init(CameraPosition, CameraLookAt, TextureSize, RenderEveryFrame);

            PlayerState = PlayerState.Get(entityId);
            VaultState = VaultState.Get(entityId);
            Overrides.Clear();

            if (PlayerState == null || VaultState == null)
            {
                Render();
                return;
            }

            UpdateEquipment();
        }

        public bool AddOverride(int id, bool canOverrideAnother = true) => AddOverride(CollectibleDesc.Get(id), canOverrideAnother);
        public bool AddOverride(CollectibleDesc desc, bool canOverrideAnother = true)
        {
            if (desc == null) return false;
            var type = desc.CollectibleType;
            if (!CanOverride(type)) return false;
            if (Overrides.Any(d => d.Id == desc.Id)) return false;
            for (int i = 0, n = Overrides.Count; i < n; i++)
            {
                if (Overrides[i].CollectibleType == type)
                {
                    if (!canOverrideAnother) return false;
                    Overrides.RemoveAtSwapBack(i);
                    break;
                }
            }
            Overrides.Add(desc);
            UpdateEquipment();
            return true;
        }
        public bool RemoveOverride(CollectibleDesc desc) => RemoveOverride(desc.Id);
        public bool RemoveOverride(int id)
        {
            for (int i = 0, n = Overrides.Count; i < n; i++)
            {
                if (Overrides[i].Id == id)
                {
                    Overrides.RemoveAtSwapBack(i);
                    UpdateEquipment();
                    return true;
                }
            }
            return false;
        }

        public static bool CanOverride(CollectibleDesc desc) => CanOverride(desc.CollectibleType);
        public static bool CanOverride(CollectibleType type) => type is CollectibleType.Hair or CollectibleType.Mask or CollectibleType.MaskPattern
            or CollectibleType.FaceAccessory or CollectibleType.FacialHair or CollectibleType.HairColor or CollectibleType.BodyColor or CollectibleType.ClothesHead
            or CollectibleType.ClothesBelt or CollectibleType.ClothesTorso or CollectibleType.ClothesArms
            or CollectibleType.ClothesLegs or CollectibleType.ClothesFeet or CollectibleType.Crown
            or CollectibleType.ClothesCape;

        public bool RemoveAllOverrides()
        {
            if (Overrides.Count <= 0) return false;
            Overrides.Clear();
            UpdateEquipment();
            return true;
        }

        private void EquipmentState_OnUpdate(EventContext dbEvent, EquipmentState oldValue, EquipmentState newValue)
        {
            if (PlayerState == null) return;
            if (newValue.EntityId != PlayerState.EntityId) return;

            UpdateEquipment();
        }

        private void EquipmentPresetState_OnUpdate(EventContext dbEvent, EquipmentPresetState oldValue, EquipmentPresetState newValue)
        {
            if (PlayerState == null) return;
            if (newValue.PlayerEntityId != PlayerState.EntityId || !newValue.Active) return;

            UpdateEquipment();
        }

        private void PlayerState_OnUpdate(EventContext dbEvent, PlayerState oldValue, PlayerState newValue)
        {
            if (PlayerState == null) return;
            if (newValue.EntityId != PlayerState.EntityId) return;

            PlayerState = newValue;
        }

        private void VaultState_OnUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
        {
            if (VaultState == null) return;
            if (newValue.EntityId != VaultState.EntityId) return;
            VaultState = newValue;
            // Vault updates are relatively rare; for now just re-render equipment when a vault value changes.
            UpdateEquipment();
        }

        private void UpdateEquipment()
        {
            if (PlayerState == null || VaultState == null) return;

            _spawnStackCount = 0;

            EquipmentRendering.RenderEquipment(PlayerState.EquipmentSlots.ToArray(), VaultState, Overrides, 0, Sappy.IncreaseSpawnStack, Sappy.DecreaseSpawnStack);

            if (_spawnStackCount == 0)
            {
                Render();
            }
        }

        [SapTarget]
        private void IncreaseSpawnStack()
        {
            _spawnStackCount++;
        }

        [SapTarget]
        private void DecreaseSpawnStack()
        {
            _spawnStackCount--;
            if (_spawnStackCount == 0)
            {
                Render();
            }
        }
    }
}