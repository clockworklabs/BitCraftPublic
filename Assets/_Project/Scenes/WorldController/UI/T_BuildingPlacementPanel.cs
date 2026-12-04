using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Codes;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Buildings;
using BitCraft.WorldGeneration_4_0.Resources;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;
using Toggle = UnityEngine.UI.Toggle;

namespace BitCraft
{
    public class T_BuildingPlacementPanel : T_Panel
    {
        public BuildingDefinition BuildingDefinition;
        public ConstructionRecipe ConstructionRecipe;
        public T_BuildingPlacementSpawn BuildingPlacementSpawn;
        public int PlacementBatchSize => T_PlacementUtilities.PlacementBatchSize;

        public Toggle DryRunToggle;
        public Toggle ClearAndLevelGroundToggle;
        public Toggle LogPlacementToggle;
        public Toggle IgnoreClaimsToggle;
        public Toggle IgnoreDimensionRulesToggle;
        public Toggle IgnoreEmpireChecksToggle;
        public Toggle IgnoreBiomesToggle;
        public Toggle ClearBeforePlacementToggle;
        public TMP_Text SelectedBuildingLabelText;

        public void OnEnable()
        {
            T_WorldController.OnInitialized += T_BuildingPlacement.Init;
            T_WorldController.OnInitialized += PopulateEmblemControls;
            T_PlacementControlsPanel.OnPlacementTypeChanged += OnPlacementTypeChanged;

            // Sync energy slider and its input field to serialized value
            if (NpcWatchtowerEnergySlider != null)
                NpcWatchtowerEnergySlider.SetValueWithoutNotify(_npcWatchtowerEnergy);

            // Set placeholder for empire name input
            if (NpcEmpireNameInput != null)
            {
                NpcEmpireNameInput.placeholder.GetComponent<TMP_Text>().text = "Ancient Dominion";
            }

            // If already connected, populate immediately
            PopulateEmblemControls();
        }

        public void OnDisable()
        {
            T_WorldController.OnInitialized -= T_BuildingPlacement.Init;
            T_WorldController.OnInitialized -= PopulateEmblemControls;
            T_PlacementControlsPanel.OnPlacementTypeChanged -= OnPlacementTypeChanged;
        }

        private void OnPlacementTypeChanged(T_PlacementTypeCode oldVal, T_PlacementTypeCode newVal)
        {
            SetVisible(newVal == T_PlacementTypeCode.Building);
        }

        public void Update()
        {
            var resourceText = BuildingPlacementSpawn?.name ?? BuildingDefinition?.name ?? "None";

            if (!SelectedBuildingLabelText.text.Equals(resourceText))
                SelectedBuildingLabelText.text = resourceText;
        }

        public void PlaceBuildingsHook()
        {
            if (BuildingPlacementSpawn == null && BuildingDefinition == null)
            {
                Debug.LogError("Missing building placement spawn or definition...");
                return;
            }

            T_SharedPreviewPoints.Instance.RestoreSource();

            var positions = T_SharedPreviewPoints.Instance.Points;
            if (positions.Count == 0)
            {
                Debug.LogError("No positions found");
                return;
            }

            var buildingName = BuildingPlacementSpawn != null
                ? BuildingPlacementSpawn.name
                : BuildingDefinition.name;

            if (!DryRunToggle.isOn)
            {
                if (!T_ConfirmModal.Instance)
                {
                    Debug.LogError("Missing T_ConfirmModal.Instance");
                    return;
                }

                var title = "Confirm Placement";
                var body = $"Place {positions.Count} '{buildingName}' buildings? This is NOT a dry run.";

                T_ConfirmModal.Instance.Open(title, body, onConfirm: () => DoPlaceBuildings(positions));
                return;
            }

            DoPlaceBuildings(positions);
        }

        private void DoPlaceBuildings(IReadOnlyCollection<Vector3> positions)
        {
            var buildingId = BuildingPlacementSpawn != null
                ? BuildingPlacementSpawn.Building.id
                : BuildingDefinition.BuildingDetails.Id;

            var biomes = BuildingPlacementSpawn != null
                ? BuildingPlacementSpawn.BiomeDefinitions
                : BuildingDefinition.Biomes.Select(a => a.Biome).ToArray();

            var constructionRecipe = BuildingPlacementSpawn != null
                ? BuildingPlacementSpawn.ConstructionRecipe
                : ConstructionRecipe;

            if (!T_BuildingPlacement.PlaceBuildingsFromLocations(
                    buildingId,
                    constructionRecipe,
                    biomes,
                    positions,
                    PlacementBatchSize,
                    T_WorldController.Instance.Biomes,
                    DryRunToggle.isOn,
                    LogPlacementToggle.isOn,
                    ClearAndLevelGroundToggle.isOn,
                    IgnoreClaimsToggle.isOn,
                    IgnoreDimensionRulesToggle.isOn,
                    IgnoreEmpireChecksToggle.isOn,
                    IgnoreBiomesToggle.isOn))
            {
                Debug.LogError("Failed to place buildings from locations");
            }
        }

        public void ClearPoints()
        {
            T_SharedPreviewPoints.Instance.Clear();
        }

        // === NPC Watchtower Placement ===
        [Header("NPC Watchtowers")]
        [SerializeField, Tooltip("Starting energy for each NPC watchtower (determines how long until it decays)")]
        private int _npcWatchtowerEnergy = 10000;

        [SerializeField, Tooltip("Constant upkeep cost per tick for NPC watchtowers (energy drained per decay cycle)")]
        private int _npcWatchtowerUpkeep = 2;

        public T_SliderInput NpcWatchtowerEnergySlider;

        [Header("NPC Empire Identity")]
        public TMP_InputField NpcEmpireNameInput;

        [Header("NPC Empire Emblem")]
        public T_CarouselInput NpcIconCarousel;
        public T_CarouselInput NpcShapeCarousel;

        [Header("NPC Empire Colors")]
        public TMP_Dropdown NpcPrimaryColorDropdown;
        public TMP_Dropdown NpcSecondaryColorDropdown;

        private int _npcIconId;
        private int _npcShapeId;
        private int _npcPrimaryColorId;
        private int _npcSecondaryColorId;
        private readonly List<int> _primaryColorIds = new();
        private readonly List<int> _secondaryColorIds = new();

        // === NPC Watchtower UI Hooks ===

        public void UpdateNpcWatchtowerEnergyFromSlider()
        {
            if (NpcWatchtowerEnergySlider != null)
                _npcWatchtowerEnergy = (int)NpcWatchtowerEnergySlider.Slider.value;
        }

        public void UpdateNpcIconFromInput()
        {
            if (NpcIconCarousel != null)
                _npcIconId = NpcIconCarousel.GetSelectedId();
        }

        public void UpdateNpcShapeFromInput()
        {
            if (NpcShapeCarousel != null)
                _npcShapeId = NpcShapeCarousel.GetSelectedId();
        }

        public void UpdateNpcPrimaryColorFromInput()
        {
            if (NpcPrimaryColorDropdown != null && _primaryColorIds.Count > 0)
                _npcPrimaryColorId = _primaryColorIds[NpcPrimaryColorDropdown.value];
        }

        public void UpdateNpcSecondaryColorFromInput()
        {
            if (NpcSecondaryColorDropdown != null && _secondaryColorIds.Count > 0)
                _npcSecondaryColorId = _secondaryColorIds[NpcSecondaryColorDropdown.value];
        }

        private void PopulateEmblemControls()
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null) return;

            // Colors live on global
            var allColors = globalConn.Db.EmpireColorDesc.Iter().ToList();

            // Icons live on region
            var allIcons = new List<BitCraft.Spacetime.EmpireIconDesc>();
            if (T_WorldControllerConnection.SpacetimeDbNetworkManager?.RegionConnections != null)
            {
                var regionConn = T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections.Values.FirstOrDefault();
                if (regionConn?.Connection is BitCraft.Spacetime.DbConnection db)
                    allIcons = db.Db.EmpireIconDesc.Iter().ToList();
            }
            if (NpcPrimaryColorDropdown != null)
            {
                var primaryColors = allColors.Where(c => !c.Color2Argb.HasValue).ToList();
                _primaryColorIds.Clear();
                NpcPrimaryColorDropdown.ClearOptions();
                var primaryOptions = new List<TMP_Dropdown.OptionData>();
                foreach (var c in primaryColors)
                {
                    _primaryColorIds.Add(c.Id);
                    var hex = ColorUtility.ToHtmlStringRGB(c.ColorArgb.ToColorARGB());
                    primaryOptions.Add(new TMP_Dropdown.OptionData($"<color=#{hex}>#{hex}</color>"));
                }
                NpcPrimaryColorDropdown.AddOptions(primaryOptions);
                if (_primaryColorIds.Count > 0)
                {
                    NpcPrimaryColorDropdown.SetValueWithoutNotify(0);
                    _npcPrimaryColorId = _primaryColorIds[0];
                }
            }

            if (NpcSecondaryColorDropdown != null)
            {
                var secondaryColors = allColors.Where(c => c.Color2Argb.HasValue).ToList();
                _secondaryColorIds.Clear();
                NpcSecondaryColorDropdown.ClearOptions();
                var secondaryOptions = new List<TMP_Dropdown.OptionData>();
                foreach (var c in secondaryColors)
                {
                    _secondaryColorIds.Add(c.Id);
                    var hex1 = ColorUtility.ToHtmlStringRGB(c.ColorArgb.ToColorARGB());
                    var hex2 = ColorUtility.ToHtmlStringRGB(c.Color2Argb.Value.ToColorARGB());
                    secondaryOptions.Add(new TMP_Dropdown.OptionData($"<color=#{hex1}>#{hex1}</color> <color=#{hex2}>#{hex2}</color>"));
                }
                NpcSecondaryColorDropdown.AddOptions(secondaryOptions);
                if (_secondaryColorIds.Count > 0)
                {
                    NpcSecondaryColorDropdown.SetValueWithoutNotify(0);
                    _npcSecondaryColorId = _secondaryColorIds[0];
                }
            }

            // Icons & Shapes (from region connection)
            // Load the EmpireIcons font atlas and extract glyph textures
            var empireIconFont = UnityEngine.Resources.Load<FontAsset>("Fonts/Icons/EmpireIcons SDF");
            if (empireIconFont == null)
                Debug.LogWarning("[NPC Watchtowers] Could not load EmpireIcons SDF FontAsset from Resources.");

            if (NpcIconCarousel != null)
            {
                var iconItems = new List<CarouselItem>();
                foreach (var icon in allIcons.Where(i => !i.IsShape))
                {
                    var ch = StaticDataHelper.UnicodeStringToChar(icon.IconUnicode);
                    iconItems.Add(new CarouselItem
                    {
                        Id = icon.Id,
                        Label = ch.ToString(),
                        Texture = ExtractGlyphTexture(empireIconFont, icon.IconUnicode)
                    });
                }
                NpcIconCarousel.SetItems(iconItems);
                _npcIconId = NpcIconCarousel.GetSelectedId();
            }

            if (NpcShapeCarousel != null)
            {
                var shapeItems = new List<CarouselItem>();
                foreach (var shape in allIcons.Where(i => i.IsShape))
                {
                    var ch = StaticDataHelper.UnicodeStringToChar(shape.IconUnicode);
                    shapeItems.Add(new CarouselItem
                    {
                        Id = shape.Id,
                        Label = ch.ToString(),
                        Texture = ExtractGlyphTexture(empireIconFont, shape.IconUnicode)
                    });
                }
                NpcShapeCarousel.SetItems(shapeItems);
                _npcShapeId = NpcShapeCarousel.GetSelectedId();
            }

            Debug.Log($"[NPC Watchtowers] Populated emblem controls: {allIcons.Count(i => !i.IsShape)} icons, {allIcons.Count(i => i.IsShape)} shapes, {_primaryColorIds.Count} primary colors, {_secondaryColorIds.Count} secondary colors");
        }

        public static Texture2D ExtractGlyphTexture(FontAsset font, string unicode)
        {
            if (font == null || string.IsNullOrEmpty(unicode))
                return null;

            var ch = StaticDataHelper.UnicodeStringToChar(unicode);
            if (!font.characterLookupTable.TryGetValue(ch, out var character))
            {
                Debug.LogWarning($"[NPC Watchtowers] Unicode '{unicode}' (char {(int)ch:X4}) not found in EmpireIcons font atlas.");
                return null;
            }

            var glyphRect = character.glyph.glyphRect;
            var w = glyphRect.width + font.atlasPadding * 2;
            var h = glyphRect.height + font.atlasPadding * 2;
            var pixels = font.atlasTexture.GetPixels(
                glyphRect.x - font.atlasPadding,
                glyphRect.y - font.atlasPadding,
                w, h);

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        public void PlaceNpcWatchtowersHook()
        {
            PlaceNpcWatchtowers();
        }

        public void ClearNpcWatchtowersHook()
        {
            ClearNpcWatchtowers();
        }

        private void PlaceNpcWatchtowers()
        {
            var coverage = CoverageDistribution.Instance;
            if (coverage?.EmpireTree == null || coverage.EmpireTree.AllNodes.Count == 0)
            {
                Debug.LogError("[NPC Watchtowers] No empire tree data. Run Coverage generation first.");
                return;
            }

            if (BuildingDefinition == null)
            {
                Debug.LogError("[NPC Watchtowers] No BuildingDefinition selected. Select a watchtower building first.");
                return;
            }

            if (_npcPrimaryColorId == 0 || _npcSecondaryColorId == 0)
            {
                Debug.LogError("[NPC Watchtowers] No empire colors selected. Ensure color dropdowns are populated (requires region connection with EmpireColorDesc data).");
                return;
            }

            var tree = coverage.EmpireTree;
            var landChunks = coverage.LandChunksSet;

            // Group watchtowers by region so each region only creates buildings within its bounds
            var perRegion = new Dictionary<int, (List<BitCraft.Spacetime.OffsetCoordinatesSmallMessage> positions, List<List<ulong>> chunkIndexLists)>();
            var skippedCount = 0;

            foreach (var empire in tree.AllNodes)
            {
                // Skip empires with no land chunks
                if (!empire.OwnedChunks.Any(c => landChunks.Contains(c)))
                    continue;

                // Determine which region this watchtower belongs to
                if (!T_PlacementUtilities.FindRegionIdForLocation(empire.WorldPosition, out var regionId, out _))
                {
                    Debug.LogWarning($"[NPC Watchtowers] Watchtower at {empire.WorldPosition} is outside all region bounds, skipping.");
                    skippedCount++;
                    continue;
                }

                if (!perRegion.ContainsKey(regionId))
                    perRegion[regionId] = (new List<BitCraft.Spacetime.OffsetCoordinatesSmallMessage>(), new List<List<ulong>>());

                // Convert watchtower world position to OffsetCoordinatesSmallMessage
                var smallHex = SmallHexTile.FromPosition(empire.WorldPosition, Dimensions.OVERWORLD);
                BitCraft.Spacetime.OffsetCoordinatesSmallMessage pos = smallHex;
                perRegion[regionId].positions.Add(pos);

                // Convert owned chunk coordinates (Vector2Int) to chunk indexes (ulong)
                var chunkIndexes = new List<ulong>();
                foreach (var chunk in empire.OwnedChunks)
                {
                    var chunkCoord = new ChunkCoordinates((short)chunk.x, (short)chunk.y, Dimensions.OVERWORLD);
                    chunkIndexes.Add(chunkCoord.ChunkIndex);
                }
                perRegion[regionId].chunkIndexLists.Add(chunkIndexes);
            }

            var totalPositions = perRegion.Values.Sum(r => r.positions.Count);
            if (totalPositions == 0)
            {
                Debug.LogWarning("[NPC Watchtowers] No valid watchtower positions found.");
                return;
            }

            var dryRun = DryRunToggle != null && DryRunToggle.isOn;
            var logResults = LogPlacementToggle == null || LogPlacementToggle.isOn;

            // Confirmation modal when NOT dry-running
            if (!dryRun)
            {
                if (T_ConfirmModal.Instance)
                {
                    var title = "Confirm NPC Watchtower Placement";
                    var body = $"Place {totalPositions} NPC watchtowers? This is NOT a dry run.";
                    T_ConfirmModal.Instance.Open(title, body,
                        onConfirm: () => SendNpcWatchtowerPlacements(perRegion, skippedCount, dryRun, logResults));
                    return;
                }
            }

            SendNpcWatchtowerPlacements(perRegion, skippedCount, dryRun, logResults);
        }

        private void SendNpcWatchtowerPlacements(
            Dictionary<int, (List<BitCraft.Spacetime.OffsetCoordinatesSmallMessage> positions, List<List<ulong>> chunkIndexLists)> perRegion,
            int skippedCount,
            bool dryRun,
            bool logResults)
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null)
            {
                Debug.LogError("[NPC Watchtowers] Global connection not available.");
                return;
            }

            // Optional: clear existing NPC empire data before placing new watchtowers.
            // Reducer calls to the same server are processed in order, so the clear
            // will complete before the subsequent form/placement calls.
            if (ClearBeforePlacementToggle != null && ClearBeforePlacementToggle.isOn && !dryRun)
            {
                var npcEmpire = globalConn.Db.EmpireState.Iter()
                    .FirstOrDefault(e => e.OwnerType == Global.EmpireOwnerType.Npc);
                if (npcEmpire != null)
                {
                    Debug.Log("[NPC Watchtowers] Clearing existing NPC empire before placement...");
                    globalConn.Reducers.WorldClearNpcEmpire();

                    var nodes = globalConn.Db.EmpireNodeState.EmpireEntityId.Filter(npcEmpire.EntityId);
                    var nodesByRegion = new Dictionary<int, List<ulong>>();
                    foreach (var node in nodes)
                    {
                        SmallHexTile tile = node.Location;
                        if (T_PlacementUtilities.FindRegionIdForLocation(tile.ToCenterPosition(), out int regionId, out _))
                        {
                            if (!nodesByRegion.TryGetValue(regionId, out var list))
                            {
                                list = new List<ulong>();
                                nodesByRegion[regionId] = list;
                            }
                            list.Add(node.EntityId);
                        }
                    }

                    foreach (var kvp in nodesByRegion)
                    {
                        if (T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(kvp.Key, out var connMan))
                        {
                            var db = connMan.Connection as BitCraft.Spacetime.DbConnection;
                            db.Reducers.WorldClearNpcWatchtowers(kvp.Value);
                        }
                    }
                }
            }

            // Populate preview points with watchtower positions so the green/red
            // dot feedback works when WorldEntityPlacementResults arrives.
            var allPositions = new List<Vector3>();
            foreach (var kvp in perRegion)
            {
                foreach (var pos in kvp.Value.positions)
                {
                    SmallHexTile tile = pos;
                    allPositions.Add(tile.ToCenterPosition(addFloatingOriginOffset: true));
                }
            }

            if (T_SharedPreviewPoints.Instance != null)
            {
                T_SharedPreviewPoints.Instance.ReplaceWith(allPositions);
                T_BuildingPlacement.ResetPlacementResults();
            }

            // Step 1: Form/ensure NPC empire on global module FIRST
            Debug.Log("[NPC Watchtowers] Forming NPC empire on global module...");

            void OnFormEmpireResult(Global.ReducerEventContext ctx, string empireName, int iconId, int shapeId, int color1Id, int color2Id)
            {
                // Unsubscribe immediately (one-shot)
                globalConn.Reducers.OnWorldFormNpcEmpire -= OnFormEmpireResult;

                if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                {
                    Debug.LogError($"[NPC Watchtowers] Failed to form NPC empire: {reason}");
                    return;
                }

                Debug.Log($"[NPC Watchtowers] NPC empire '{empireName}' formed successfully. Proceeding with watchtower placement...");

                // Step 2: Now send watchtower placements to each region
                SendNpcWatchtowerPlacementsToRegions(perRegion, skippedCount, dryRun, logResults);
            }

            var npcEmpireName = NpcEmpireNameInput != null && !string.IsNullOrWhiteSpace(NpcEmpireNameInput.text)
                ? NpcEmpireNameInput.text
                : "";

            globalConn.Reducers.OnWorldFormNpcEmpire += OnFormEmpireResult;
            globalConn.Reducers.WorldFormNpcEmpire(npcEmpireName, _npcIconId, _npcShapeId, _npcPrimaryColorId, _npcSecondaryColorId);
        }

        private void SendNpcWatchtowerPlacementsToRegions(
            Dictionary<int, (List<BitCraft.Spacetime.OffsetCoordinatesSmallMessage> positions, List<List<ulong>> chunkIndexLists)> perRegion,
            int skippedCount,
            bool dryRun,
            bool logResults)
        {
            var buildingDescId = BuildingDefinition.BuildingDetails.Id;
            var biomes = BuildingDefinition.Biomes
                .Select(a => T_PlacementUtilities.GetBiomeIndex(T_WorldController.Instance.Biomes, a.Biome))
                .ToList();

            var clearAndLevelGround = ClearAndLevelGroundToggle != null && ClearAndLevelGroundToggle.isOn;
            var ignoreBiomes = IgnoreBiomesToggle != null && IgnoreBiomesToggle.isOn;
            var ignoreClaims = IgnoreClaimsToggle != null && IgnoreClaimsToggle.isOn;
            var ignoreDimensionRules = IgnoreDimensionRulesToggle != null && IgnoreDimensionRulesToggle.isOn;

            var totalPositions = perRegion.Values.Sum(r => r.positions.Count);
            var totalChunks = perRegion.Values.Sum(r => r.chunkIndexLists.Sum(c => c.Count));
            Debug.Log($"[NPC Watchtowers] {(dryRun ? "DRY RUN: " : "")}Placing {totalPositions} watchtowers with {totalChunks} total territory chunks across {perRegion.Count} region(s) " +
                      $"(energy={_npcWatchtowerEnergy}, upkeep={_npcWatchtowerUpkeep}, buildingDescId={buildingDescId})" +
                      (skippedCount > 0 ? $", skipped {skippedCount} out-of-bounds" : ""));

            foreach (var kvp in perRegion)
            {
                if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(kvp.Key, out var connMan))
                {
                    Debug.LogError($"[NPC Watchtowers] No connection for region {kvp.Key}");
                    continue;
                }

                var db = connMan.Connection as BitCraft.Spacetime.DbConnection;
                db.Reducers.WorldPlaceNpcWatchtowers(
                    kvp.Value.positions,
                    kvp.Value.chunkIndexLists,
                    _npcWatchtowerEnergy,
                    _npcWatchtowerUpkeep,
                    buildingDescId,
                    biomes,
                    dryRun,
                    logResults,
                    clearAndLevelGround,
                    ignoreBiomes,
                    ignoreClaims,
                    ignoreDimensionRules
                );

                Debug.Log($"[NPC Watchtowers] Sent {kvp.Value.positions.Count} watchtowers to region {kvp.Key}" +
                          (dryRun ? " [DRY RUN]" : ""));
            }
        }

        private void ClearNpcWatchtowers()
        {
            if (T_ConfirmModal.Instance)
            {
                var title = "Clear All NPC Watchtowers";
                var body = "This will delete all NPC watchtower buildings, their territory chunks, " +
                           "active sieges, and the NPC empire itself. This cannot be undone.";
                T_ConfirmModal.Instance.Open(title, body, onConfirm: DoClearNpcWatchtowers);
                return;
            }

            DoClearNpcWatchtowers();
        }

        private void DoClearNpcWatchtowers()
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null)
            {
                Debug.LogError("[NPC Watchtowers] No global connection");
                return;
            }

            // Find the NPC empire
            var npcEmpire = globalConn.Db.EmpireState.Iter()
                .FirstOrDefault(e => e.OwnerType == Global.EmpireOwnerType.Npc);
            if (npcEmpire == null)
            {
                Debug.LogWarning("[NPC Watchtowers] No NPC empire found, nothing to clear");
                return;
            }

            // Collect all NPC watchtower entity IDs and group by region
            var nodesByRegion = new Dictionary<int, List<ulong>>();
            var nodes = globalConn.Db.EmpireNodeState.EmpireEntityId.Filter(npcEmpire.EntityId);
            int totalNodes = 0;

            foreach (var node in nodes)
            {
                SmallHexTile tile = node.Location;
                if (T_PlacementUtilities.FindRegionIdForLocation(tile.ToCenterPosition(), out int regionId, out _))
                {
                    if (!nodesByRegion.TryGetValue(regionId, out var list))
                    {
                        list = new List<ulong>();
                        nodesByRegion[regionId] = list;
                    }
                    list.Add(node.EntityId);
                }
                else
                {
                    Debug.LogWarning($"[NPC Watchtowers] Could not find region for watchtower entity {node.EntityId}");
                }
                totalNodes++;
            }

            Debug.Log($"[NPC Watchtowers] Clearing {totalNodes} watchtowers across {nodesByRegion.Count} region(s) and NPC empire {npcEmpire.EntityId}");

            // 1) Delete global empire state (nodes, chunks, sieges, empire)
            globalConn.Reducers.WorldClearNpcEmpire();

            // 2) Delete building entities on each region
            foreach (var kvp in nodesByRegion)
            {
                if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(kvp.Key, out var connMan))
                {
                    Debug.LogError($"[NPC Watchtowers] No connection for region {kvp.Key}");
                    continue;
                }

                var db = connMan.Connection as BitCraft.Spacetime.DbConnection;
                db.Reducers.WorldClearNpcWatchtowers(kvp.Value);
                Debug.Log($"[NPC Watchtowers] Sent clear for {kvp.Value.Count} buildings to region {kvp.Key}");
            }

            // Clear stale "Show Existing Empires" view if active
            T_NoiseAreaTool.Instance?.ClearShowExistingEmpires();
        }
    }
}