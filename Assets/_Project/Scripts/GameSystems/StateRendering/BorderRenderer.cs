using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft
{
    class BorderRenderer : MonoBehaviour
    {
        public enum BorderType
        {
            ClaimOwned,
            ClaimNotInteractable,
            ClaimPlacementPreview,
            Building,
            ProjectSite,
            ClaimNeutral,
            ClaimUnclaimed,
        }

        [Serializable]
        public struct BorderMaterialInfo
        {
            public BorderType Type;
            public Material Mat;
        }

        class BorderInfo
        {
            public ulong Id;
            //public BorderType Type;
            public Func<BorderType> TypeGetter;//This COULD'VE been a field, except we get ClaimDescriptions before player is instantiated, so we need to delay type assignment
            public HashSet<SmallHexTile> Footprint = new(100);
            public Mesh BorderMesh;
            public Mesh SelectionMesh;
            public GameObject ActiveGameObject;
            public Coroutine UpdateCoroutine;
            public bool Dirty = false;
            public int VisibilityCounter;
        }

        public static BorderRenderer Instance { get; private set; }

        public BorderMaterialInfo[] BorderMaterials;
        public Dictionary<BorderType, Material> BorderMatsDict;
        public Material[] PlayerPositionCulledMaterials; //Some materials use special shader to limit how far players can see. These materials need special logic for updating parameters

        [Tooltip("Shape of the stake-and-rope fence around project sites")]
        public HexMeshGenerator.FenceSettings ProjectSiteFence = HexMeshGenerator.FenceSettings.Default();

        private static readonly int ShaderPropPlayerPosition = Shader.PropertyToID("_PlayerPosition");
        private static readonly int ShaderPropFarDistance = Shader.PropertyToID("_FarDistance");

        private static Dictionary<ulong, BorderInfo> Borders = new Dictionary<ulong, BorderInfo>();
        private static int AllBordersVisibilityCounter;



        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            InstantiateMaterials();
            BorderMatsDict = new Dictionary<BorderType, Material>(BorderMaterials.Length);
            foreach (var matInfo in BorderMaterials)
            {
                BorderMatsDict.Add(matInfo.Type, matInfo.Mat);
            }

            UserPrefs.EntityRadius.ValueChanged += EntityRadius_OnValueChanged;
            VisibleEntityManager.OnCenterTileChanged += VisibleEntityManager_OnCenterTileChanged;
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        public void Init()
        {
            foreach (var cs in SpacetimeService.conn.Db.ClaimState.Iter())
            {
                ClaimState_OnInsert(null, cs);
            }

            SpacetimeService.conn.Db.ClaimState.OnInsert += ClaimState_OnInsert;
            SpacetimeService.conn.Db.ClaimState.OnUpdate += ClaimDescriptionsTable_OnUpdate;
            SpacetimeService.conn.Db.ClaimState.OnDelete += ClaimDescriptionsTable_OnDelete;
            SpacetimeService.conn.Db.ClaimLocalState.OnUpdate += ClaimLocalState_OnUpdate;
            SpacetimeService.conn.Db.ClaimTileState.OnInsert += ClaimedTilesTable_OnInsert;
            SpacetimeService.conn.Db.ClaimTileState.OnBeforeDelete += ClaimedTilesTable_OnBeforeDelete;
        }

        #region Materials
        private void InstantiateMaterials()
        {
            //Prevents materials whose parameters change from showing up in git
            for (int i = 0; i < PlayerPositionCulledMaterials.Length; i++)
            {
                var oldMat = PlayerPositionCulledMaterials[i];
                var newMat = new Material(oldMat);
                PlayerPositionCulledMaterials[i] = newMat;

                for (int j = 0; j < BorderMaterials.Length; j++)
                {
                    if (BorderMaterials[j].Mat == oldMat)
                    {
                        BorderMaterials[j].Mat = newMat;
                    }
                }
            }
        }

        private void VisibleEntityManager_OnCenterTileChanged(LargeHexTile previousCenter, LargeHexTile newCenter)
        {
            var worldPos = newCenter.ToCenterPosition2();
            var shaderPos = new Vector4(worldPos.x, 0, worldPos.y);
            foreach (var mat in PlayerPositionCulledMaterials)
            {
                mat.SetVector(ShaderPropPlayerPosition, shaderPos);
            }
        }

        private void EntityRadius_OnValueChanged(int newValue)
        {
            var shaderRadius = (HexMetrics.TerrainOuterRadius + HexMetrics.TerrainInnerRadius) * newValue;
            foreach (var mat in PlayerPositionCulledMaterials)
            {
                mat.SetFloat(ShaderPropFarDistance, shaderRadius); //We use inner+outer radius to approximate hexagonal view area with a circle
            }
        }
        #endregion

        #region GameState Events
        private void ClaimState_OnInsert(EventContext context, ClaimState row)
        {
            SetBorderTypeGetter(row.EntityId, () => ClaimTypeGetter(row.EntityId));
        }

        private void ClaimDescriptionsTable_OnUpdate(EventContext dbEvent, ClaimState oldValue, ClaimState newValue)
        {
            UpdateBorderMaterial(newValue.EntityId);
        }

        private void ClaimDescriptionsTable_OnDelete(EventContext dbEvent, ClaimState deletedValue)
        {
            SetBorderTypeGetter(deletedValue.EntityId, null);
        }

        private void ClaimLocalState_OnUpdate(EventContext dbEvent, ClaimLocalState oldValue, ClaimLocalState newValue)
        {
            UpdateBorderMaterial(newValue.EntityId);
        }

        private void ClaimedTilesTable_OnInsert(EventContext dbEvent, ClaimTileState insertedValue)
        {
            // This needs to be a slow FindByEntityId since we can't guarantee insert order and location might be added after the claimtile
            var location = SpacetimeService.conn.Db.LocationState.EntityId.Find(insertedValue.EntityId);
            if (location == null)
            {
                return;
            }
            BorderAddTile(insertedValue.ClaimId, location.SmallHexTileCoordinates);
        }

        private void ClaimedTilesTable_OnBeforeDelete(EventContext dbEvent, ClaimTileState deletedValue)
        {
            var location = SpacetimeService.conn.Db.LocationState.EntityId.Find(deletedValue.EntityId);
            if (location == null)
            {
                Debug.LogError("Missing LocationState for ClaimTileState in OnBeforeDelete!");
                return;
            }
            BorderRemoveTile(deletedValue.ClaimId, location.SmallHexTileCoordinates);
        }
        #endregion

        public static void BorderAddTile(ulong borderId, SmallHexTile tile)
        {
            var border = GetOrAddBorder(borderId);

            if (border.Footprint.Add(tile))
            {
                QueueBorderUpdate(border);
            }
        }

        public static void BorderAddTiles(ulong borderId, IEnumerable<SmallHexTile> tiles)
        {
            var border = GetOrAddBorder(borderId);

            var oldCount = border.Footprint.Count;
            foreach (var tile in tiles)
            {
                border.Footprint.Add(tile);
            }
            if (border.Footprint.Count != oldCount)
            {
                QueueBorderUpdate(border);
            }
        }

        public static void SetBorderTypeGetter(ulong borderId, Func<BorderType> typeGetter)
        {
            var border = GetOrAddBorder(borderId);
            border.TypeGetter = typeGetter;
            //The mesh (wall vs fence) and material depend on the type. A border can already have been built with the default
            //claim type, e.g. when a project site is spawned while all borders are visible during placement, so rebuild it.
            if (border.ActiveGameObject != null)
            {
                border.Dirty = true;
            }
            if (border.VisibilityCounter + AllBordersVisibilityCounter > 0)
            {
                ShowBorder(border);
            }
        }

        public static void BorderRemoveTile(ulong borderId, SmallHexTile tile)
        {
            if (Borders.TryGetValue(borderId, out var border))
            {
                if (border.Footprint.Remove(tile))
                {
                    if (border.Footprint.Count == 0)
                    {
                        RemoveBorder(borderId);
                    }
                    else
                    {
                        QueueBorderUpdate(border);
                    }
                }
            }
        }

        public static void BorderRemoveTiles(ulong borderId, IEnumerable<SmallHexTile> tiles)
        {
            if (Borders.TryGetValue(borderId, out var border))
            {
                var oldCount = border.Footprint.Count;
                foreach (var tile in tiles)
                {
                    border.Footprint.Remove(tile);
                }
                if (border.Footprint.Count != oldCount)
                {
                    if (border.Footprint.Count == 0)
                    {
                        RemoveBorder(borderId);
                    }
                    else
                    {
                        QueueBorderUpdate(border);
                    }
                }
            }
        }

        public static void IncrementBorderVisibilityCounter(ulong borderId)
        {
            if (!Borders.TryGetValue(borderId, out var border))
            {
                return;
            }

            border.VisibilityCounter = Math.Max(0, border.VisibilityCounter + 1);
            if (border.VisibilityCounter + AllBordersVisibilityCounter == 1)
            {
                ShowBorder(border);
            }
        }

        public static void RemoveBorder(ulong borderId)
        {
            if (!Borders.TryGetValue(borderId, out var border))
            {
                return;
            }

            if (border.UpdateCoroutine != null)
            {
                Instance.StopCoroutine(border.UpdateCoroutine);
                border.UpdateCoroutine = null;
            }

            if (border.ActiveGameObject != null)
            {
                border.ActiveGameObject.SetActive(false);
                Destroy(border.ActiveGameObject);
                Destroy(border.BorderMesh);
                Destroy(border.SelectionMesh);
                border.ActiveGameObject = null;
            }
            Borders.Remove(borderId);
        }

        public static void DecrementBorderVisibilityCounter(ulong borderId)
        {
            if (!Borders.TryGetValue(borderId, out var border))
            {
                return;
            }

            border.VisibilityCounter = Math.Max(0, border.VisibilityCounter - 1);
            if (border.VisibilityCounter + AllBordersVisibilityCounter == 0)
            {
                HideBorder(border);
            }
        }

        public static void IncrementAllBordersVisibilityCounter()
        {
            AllBordersVisibilityCounter = Math.Max(0, AllBordersVisibilityCounter + 1);
            if (AllBordersVisibilityCounter == 1)
            {
                foreach (var border in Borders)
                {
                    ShowBorder(border.Value);
                }
            }
        }

        public static void DecrementAllBordersVisibilityCounter()
        {
            AllBordersVisibilityCounter = Math.Max(0, AllBordersVisibilityCounter - 1);
            if (AllBordersVisibilityCounter == 0)
            {
                foreach (var border in Borders)
                {
                    if (AllBordersVisibilityCounter + border.Value.VisibilityCounter == 0)
                    {
                        HideBorder(border.Value);
                    }
                }
            }
        }



        private static BorderInfo GetOrAddBorder(ulong borderId)
        {
            if (!Borders.TryGetValue(borderId, out var border))
            {
                border = new BorderInfo();
                border.Id = borderId;

                Borders.Add(borderId, border);

                SetBorderTypeGetter(borderId, () => ClaimTypeGetter(borderId));

                if (AllBordersVisibilityCounter > 0)
                {
                    QueueBorderUpdate(border);
                    ShowBorder(border);
                }
            }
            return border;
        }

        private static BorderType ClaimTypeGetter(ulong borderId)
        {
            if (ClaimState.TryGet(borderId, out var claim))
            {
                if (claim.Neutral)
                {
                    return BorderType.ClaimNeutral;
                }
                if (claim.OwnerPlayerEntityId == 0 || claim.LocalState.Supplies == 0f)
                {
                    return BorderType.ClaimUnclaimed;
                }
                return claim.CanInteractWith(ClaimPermission.Usage) ? BorderType.ClaimOwned : BorderType.ClaimNotInteractable;
            }
            return BorderType.ClaimUnclaimed;
        }

        private static void ShowBorder(BorderInfo border)
        {
            if (border.ActiveGameObject != null)
            {
                border.ActiveGameObject.SetActive(true);
            }

            if (border.Dirty || border.ActiveGameObject == null)
            {
                if (border.UpdateCoroutine != null)
                {
                    Instance.StopCoroutine(border.UpdateCoroutine);
                    border.UpdateCoroutine = null;
                }

                BorderUpdateMeshNow(border);
            }
        }

        private static void HideBorder(BorderInfo border)
        {
            if (border.ActiveGameObject != null)
            {
                border.ActiveGameObject.SetActive(false);
            }

            if (border.UpdateCoroutine != null)
            {
                Instance.StopCoroutine(border.UpdateCoroutine);
                border.UpdateCoroutine = null;
            }
        }

        private static void QueueBorderUpdate(BorderInfo border)
        {
            if (border.UpdateCoroutine != null)
            {
                return;
            }

            border.Dirty = true;
            if (border.VisibilityCounter + AllBordersVisibilityCounter > 0)
            {
                border.UpdateCoroutine = Instance.StartCoroutine(BorderUpdateCoroutine(border));
            }
        }

        private static IEnumerator BorderUpdateCoroutine(BorderInfo border)
        {
            yield return new WaitForSeconds(0.1f);
            BorderUpdateMeshNow(border);
        }

        private static void BorderUpdateMeshNow(BorderInfo border)
        {
            border.Dirty = false;
            border.UpdateCoroutine = null;

            if (border.Footprint.Count == 0)
            {
                if (border.ActiveGameObject != null)
                {
                    border.ActiveGameObject.SetActive(false);
                    Destroy(border.ActiveGameObject);
                    Destroy(border.BorderMesh);
                    Destroy(border.SelectionMesh);
                    border.ActiveGameObject = null;
                }
                return;
            }

            if (border.TypeGetter == null)
            {
                // Border's claim description is unknown at the moment, don't render.
                return;
            }

            Mesh mesh;
            if (border.TypeGetter() == BorderType.ProjectSite)
            {
                //Project sites get a wooden stake-and-rope fence: reads as a blocked-off area that's under construction
                mesh = HexMeshGenerator.GenerateFenceMesh(border.Footprint, Instance.ProjectSiteFence);
            }
            else
            {
                //Claims: translucent vertical wall, tall enough to stay visible over grass and other short resources
                const float DISTANCE_FROM_CENTER_MULTIPLIER_OUTSIDE = 0.95f;
                const float DISTANCE_FROM_CENTER_MULTIPLIER_HOLE = 2 - DISTANCE_FROM_CENTER_MULTIPLIER_OUTSIDE;
                mesh = HexMeshGenerator.GenerateWallMesh(border.Footprint, new HexMeshGenerator.WallGenerationSettings()
                {
                    WallHeight = 3f,
                    DistanceFromTileCenterMultiplierOutside = DISTANCE_FROM_CENTER_MULTIPLIER_OUTSIDE,
                    DistanceFromTileCenterMultiplierHole = DISTANCE_FROM_CENTER_MULTIPLIER_HOLE,
                    UvScaleX = 0.1f,
                    ReverseTriangles = false
                });
            }
            if (border.ActiveGameObject == null)
            {
                GameObject go = new GameObject();
                go.name = $"Border{border.Id}";
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = Instance.GetMaterialForBorder(border);
                border.ActiveGameObject = go;
            }
            else
            {
                Destroy(border.BorderMesh);
                border.ActiveGameObject.transform.position = Vector3.zero;
                border.ActiveGameObject.GetComponent<MeshRenderer>().sharedMaterial = Instance.GetMaterialForBorder(border);
            }
            border.BorderMesh = mesh;
            border.ActiveGameObject.GetComponent<MeshFilter>().sharedMesh = mesh;

            if (border.TypeGetter() == BorderType.ProjectSite)
            {
                SetupProjectSite(border);
            }
        }

        private static void SetupProjectSite(BorderInfo border)
        {
            Destroy(border.SelectionMesh);

            var entity = border.ActiveGameObject.GetComponent<FeatureEntity>();
            if (entity == null)
            {
                entity = border.ActiveGameObject.AddComponent<FeatureEntity>();
            }
            entity.EntityId = border.Id;

            var selection = border.ActiveGameObject.transform.Find("SelectionCollider");
            if (selection == null)
            {
                selection = new GameObject("SelectionCollider").transform;
                selection.SetParent(border.ActiveGameObject.transform, false);
            }
            selection.gameObject.layer = LayerMask.NameToLayer("BuildingColliders");

            var collider = selection.GetComponent<MeshCollider>();
            if (collider == null)
            {
                collider = selection.gameObject.AddComponent<MeshCollider>();
            }

            var selectionMesh = HexMeshGenerator.GenerateProjectSiteSelectionMesh(border.Footprint, Instance.ProjectSiteFence);
            collider.sharedMesh = selectionMesh;
            border.SelectionMesh = selectionMesh;
            ProjectSiteEntity.SetOutlineRenderers(border.Id, border.ActiveGameObject.GetComponent<MeshRenderer>());
        }

        public static void UpdateBorderMaterial(ulong borderId)
        {
            if (!Borders.TryGetValue(borderId, out var border) || border.ActiveGameObject == null)
            {
                return;
            }
            border.ActiveGameObject.GetComponent<MeshRenderer>().sharedMaterial = Instance.GetMaterialForBorder(border);
        }

        private Material GetMaterialForBorder(BorderInfo border)
        {
            var type = border.TypeGetter?.Invoke() ?? 0;
            if (!BorderMatsDict.TryGetValue(type, out var mat))
            {
                Debug.LogError($"Material for border type {type} not set");
            }
            return mat;
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            foreach (var border in Borders.Values)
            {
                if (border.ActiveGameObject != null)
                {
                    border.ActiveGameObject.transform.position += offsetDelta;
                }
            }

            foreach (var mat in PlayerPositionCulledMaterials)
            {
                mat.SetVector(ShaderPropPlayerPosition, Vector3.zero);
            }

        }
    }
}