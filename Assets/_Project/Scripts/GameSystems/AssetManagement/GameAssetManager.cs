using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;

namespace BitCraft.GameSystems.AssetManagement
{
    public struct LoadStatus
    {
        public bool Complete;
        public float Progress;
    }

    public class GameAssetManager : MonoBehaviour
    {
        [SerializeField]
        private Sprite _defaultBuildingIcon;
        private Sprite DefaultBuildingIcon => _defaultBuildingIcon;

        [SerializeField]
        private GameObject _defaultBuildingModel;
        private GameObject DefaultBuildingModel => _defaultBuildingModel;

        [SerializeField]
        private Sprite _defaultItemIcon;
        private Sprite DefaultItemIcon => _defaultItemIcon;

        [SerializeField]
        private GameObject _defaultItemModel;
        private GameObject DefaultItemModel => _defaultItemModel;

        [SerializeField]
        private GameObject _defaultResourceModel;
        private GameObject DefaultResourceModel => _defaultResourceModel;

        [SerializeField]
        private AssetReference _localPlayerModel;
        public static LocalPlayerAction LocalPlayerModel { get; private set; }

        [SerializeField]
        private AssetReference _playerModel;
        public static Player PlayerModel { get; private set; }

        [SerializeField]
        private AssetReference _defaultEnemyModel;
        public static EnemyEntity DefaultEnemyModel { get; private set; }

        [SerializeField]
        private AssetReference _defaultNpcModel;
        public static NpcEntity DefaultNpcModel { get; private set; }

        [SerializeField]
        private AssetReference _defaultDroppedInventoryModel;
        public static DroppedInventoryEntity DefaultDroppedInventoryModel { get; private set; }

        private static GameAssetManager Instance { get; set; }

        private bool _Loaded;

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
        }

        public static void LoadAllAssets(Action<LoadStatus> status)
        {
            if (Instance._Loaded)
            {
                status?.Invoke(new LoadStatus
                {
                    Progress = 1f,
                    Complete = true
                });
                return;
            }

            //Set Default Assets
            BuildingAssetManager.DefaultSprite = Instance.DefaultBuildingIcon;
            BuildingAssetManager.DefaultModelPrefab = Instance.DefaultBuildingModel;
            ItemAssetManager.DefaultModelPrefab = Instance.DefaultItemModel;
            ItemAssetManager.DefaultSprite = Instance.DefaultItemIcon;
            GameResourceAssetManager.DefaultModels.available = Instance.DefaultResourceModel;
            SkillAssetManager.DefaultSprite = Instance.DefaultItemIcon;

            // Increment this number when ever a new asset/default asset has been added to the Game Asset Manager to handle
            var totalLoadCount = 15;
            var currentLoadCount = 0;

            Action onLoad = () =>
            {
                ++currentLoadCount;
                Instance._Loaded = totalLoadCount == currentLoadCount;
                status?.Invoke(new LoadStatus
                {
                    Progress = (float)currentLoadCount / totalLoadCount,
                    Complete = totalLoadCount == currentLoadCount
                });
            };

            Instance._localPlayerModel.LoadAssetAsync<GameObject>().Completed += handle =>
            {
                LocalPlayerModel = handle.Result.GetComponent<LocalPlayerAction>();
                onLoad();
            };

            Instance._playerModel.LoadAssetAsync<GameObject>().Completed += handle =>
            {
                PlayerModel = handle.Result.GetComponent<Player>();
                onLoad();
            };

            Instance._defaultEnemyModel.LoadAssetAsync<GameObject>().Completed += handle =>
            {
                DefaultEnemyModel = handle.Result.GetComponent<EnemyEntity>();
                onLoad();
            };

            Instance._defaultNpcModel.LoadAssetAsync<GameObject>().Completed += handle =>
            {
                DefaultNpcModel = handle.Result.GetComponent<NpcEntity>();
                onLoad();
            };

            Instance._defaultDroppedInventoryModel.LoadAssetAsync<GameObject>().Completed += handle =>
            {
                DefaultDroppedInventoryModel = handle.Result.GetComponent<DroppedInventoryEntity>();
                onLoad();
            };

            CustomizationManager.LoadAssets(onLoad);

            BuildingAssetManager.LoadAssets(onLoad);

            var items = ItemDesc.Enumerator.ToArray();
            AddressableAssetsManager.PreLoadItemSprites(items, onLoad);
            AddressableAssetsManager.PreLoadItemModels(items, onLoad);

            SkillAssetManager.LoadAssets(onLoad);

            GameResourceAssetManager.LoadAssets(onLoad);

            AddressableAssetsManager.PreLoadUISprites(onLoad);
            AddressableAssetsManager.PreLoadUIFonts(onLoad);

            WallBuilder.Shared.LoadAssets(onLoad);

            RecipePerformance.LoadAssets(onLoad);
        }
    }
}