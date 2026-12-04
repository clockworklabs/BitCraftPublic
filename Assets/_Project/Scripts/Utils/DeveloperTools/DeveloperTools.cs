using System;
using UnityEngine;

namespace BitCraft.DeveloperTools
{
    public class DeveloperTools : MonoBehaviour
    {
        [SerializeField] private Material _devChunkBorderMaterial;
        [SerializeField] private Material _devRegionBorderMaterial;
        [SerializeField] private Material _playerChunkBorderMaterial;
        [SerializeField] private Material _pathfindingChunkGraphMaterial;
        [SerializeField] private GameObject _playerGhostPrefab;
        [SerializeField] private GameObject _enemyGhostPrefab;

        private IDeveloperTool[] _developerTools;

        private void Awake()
        {
            _developerTools = new IDeveloperTool[]
            {
                new DevChunkBorderTool(_devChunkBorderMaterial, _devRegionBorderMaterial),
                new FPSDisplay(),
                new CoordDisplay(),
                new PlayerGhostTool(_playerGhostPrefab, _enemyGhostPrefab),
                new PlayerChunkBorderTool(_playerChunkBorderMaterial),
                new SpacetimeDBStatsTool(),
                new LightFootprintRenderer(),
#if !BITCRAFT_PRODUCTION
                new ExceptionIndicatorTool(),
                new WindDisplay(),
                //new PathfindingChunkGraphTool(_pathfindingChunkGraphMaterial)
#endif
            };

            UserPrefs.EnableDebugKeys.ValueChanged += EnableDebugKeys_ValueChanged;
        }

        private void EnableDebugKeys_ValueChanged(bool enabled)
        {
            if (!enabled) //Disable all dev tools when setting gets turned off
            {
                foreach (var tool in _developerTools)
                {
                    if (tool.MustEnableInSettings)
                    {
                        while (tool.IsEnabled) //Some tools have more than two states
                        {
                            tool.OnToggle();
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (Player.Local == null)
            {
                return;
            }

            bool shiftPressed = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            foreach (var developerTool in _developerTools)
            {
                if (Input.GetKeyDown(developerTool.Hotkey) && developerTool.HotKeyModifierShift == shiftPressed &&
                    (!developerTool.MustEnableInSettings || UserPrefs.EnableDebugKeys.Value))
                {
                    ToggleDeveloperTool(developerTool);
                }
                if (developerTool.IsEnabled)
                {
                    developerTool.DoUpdate();
                }
            }
        }

        private static void ToggleDeveloperTool(IDeveloperTool developerTool)
        {
            Debug.Log($"Toggled {developerTool.Name}");
            developerTool.OnToggle();
        }

        private void OnGUI()
        {
            foreach (var developerTool in _developerTools)
            {
                if (developerTool.IsEnabled)
                {
                    developerTool.DoGUI();
                }
            }
        }
    }
}