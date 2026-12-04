using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;
using BitCraft;
using BitCraft.StaticData;

namespace HexGridUtil
{
    public class FootprintTileMarkerCreationTool : MonoBehaviour
    {
        [SerializeField]
        private InteriorToolUserPrefsToggleComponent toggleTilesRenderedOnModels;

        [SerializeField]
        private FootprintMarker _footprintMarkerPrefab;

        [SerializeField]
        private Color _hitbox;

        [SerializeField]
        private Color _walkable;

        [SerializeField]
        private Color _walkableResource;

        [SerializeField]
        private Color _perimeter;

        [SerializeField]
        private Color _center;

        [SerializeField]
        private Color _portal;

        /// <summary>
        /// Connected in the Toggle's options in the inspector in Interior Tool Scene
        /// </summary>
        public void OnToggleRenderOnTop(bool value)
        {
            FootprintMarker[] markers = FindObjectsOfType<FootprintMarker>(true);

            foreach (FootprintMarker marker in markers)
            {
                if (marker.Renderer == null)
                {
                    continue;
                }

                if (value)
                {
                    marker.AlwaysRenderOnTop = true;
                }
                else
                {
                    marker.AlwaysRenderOnTop = marker.IsDebugTiles;
                }
            }
        }

        /// <summary>
        /// Connected in the Toggle's options in the inspector in Interior Tool Scene
        /// </summary>
        public void OnToggleRenderDebugTiles(bool value)
        {
            FootprintMarker[] markers = FindObjectsOfType<FootprintMarker>(true);

            foreach (FootprintMarker marker in markers)
            {
                if (marker.Renderer == null)
                {
                    continue;
                }

                if (marker.IsDebugTiles)
                {
                    marker.Renderer.enabled = value;
                }
            }
        }

        public FootprintMarker InstantiateMarker(HexCoordinates coordinates, FootprintMode mode)
        {
            return InstantiateMarker(coordinates.ToCenterPosition(), mode);
        }

        public FootprintMarker InstantiateMarker(XZ coordinates, FootprintMode mode)
        {
            return InstantiateMarker(coordinates.ToWorldPosition(), mode);
        }

        public FootprintMarker InstantiateMarker(XZ coordinates, FootprintType mode)
        {
            return InstantiateMarker(coordinates, FootprintBuildingTool.ToFootprintToolMode(mode));
        }

        public FootprintMarker InstantiateMarker(Footprint.Tile tile)
        {
            return InstantiateMarker(tile.xz, FootprintBuildingTool.ToFootprintToolMode(tile.type));
        }

        public FootprintMarker InstantiateMarkerDebug(XZ coordinates, Color color, float scale, float yDelta)
        {
            FootprintMarker marker = InstantiateMarker(coordinates.ToWorldPosition(), FootprintMode.Walkable);
            marker.transform.localScale = new Vector3(scale, scale, scale);
            marker.Material.color = color;
            marker.transform.localPosition += new Vector3(0, yDelta, 0);
            marker.AlwaysRenderOnTop = true;
            marker.IsDebugTiles = true;

            return marker;
        }

        private FootprintMarker InstantiateMarker(Vector3 worldPosition, FootprintMode mode)
        {
            FootprintMarker marker = Instantiate(_footprintMarkerPrefab);

            marker.transform.position = worldPosition;
            switch (mode)
            {
                case FootprintMode.Hitbox:
                    marker.Material.color = _hitbox;
                    break;
                case FootprintMode.Walkable:
                    marker.Material.color = _walkable;
                    break;
                case FootprintMode.Perimeter:
                    marker.Material.color = _perimeter;
                    break;
                case FootprintMode.Center:
                    marker.Material.color = _center;
                    break;
                case FootprintMode.Portal:
                    marker.Material.color = _portal;
                    break;
                case FootprintMode.WalkableResource:
                    marker.Material.color = _walkableResource;
                    break;
            }

            marker.AlwaysRenderOnTop = this.toggleTilesRenderedOnModels?.CurrentValue ?? false;
            marker.IsDebugTiles = false;

            return marker;
        }
    }
}