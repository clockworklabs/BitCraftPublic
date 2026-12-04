using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;

namespace BitCraft
{
    /// <summary>
    /// WorldController panel for editing the NPC empire identity (name, emblem, colors)
    /// and managing watchtower chunk territory assignments via the chunk paint tool.
    /// Visible when the ChunkEditor tool is selected.
    /// </summary>
    public class T_NpcEmpireEditorPanel : T_Panel
    {
        public static T_NpcEmpireEditorPanel Instance;

        [Header("Empire Identity")]
        public GameObject EmpireContentRoot;
        public TMP_InputField EmpireNameInput;
        public T_CarouselInput IconCarousel;
        public T_CarouselInput ShapeCarousel;
        public TMP_Dropdown PrimaryColorDropdown;
        public TMP_Dropdown SecondaryColorDropdown;
        public TMP_Text StatusLabel;

        [Header("Watchtower List")]
        public TMP_Dropdown WatchtowerDropdown;
        public TMP_Text WatchtowerInfoLabel;

        // Internal state
        private readonly List<int> _primaryColorIds = new();
        private readonly List<int> _secondaryColorIds = new();
        private int _selectedIconId;
        private int _selectedShapeId;
        private int _selectedPrimaryColorId;
        private int _selectedSecondaryColorId;

        private ulong _npcEmpireEntityId;
        private readonly List<ulong> _watchtowerEntityIds = new();

        public override void Awake()
        {
            base.Awake();
            Instance = this;
        }

        public void OnEnable()
        {
            T_WorldController.OnInitialized += PopulateAll;
            T_ToolManager.OnToolChanged += OnToolChanged;
            T_ChunkPaintTool.OnChunksCommitted += OnChunksCommitted;
            SubscribeReducerResults();
            PopulateAll();
        }

        public void OnDisable()
        {
            T_WorldController.OnInitialized -= PopulateAll;
            T_ToolManager.OnToolChanged -= OnToolChanged;
            T_ChunkPaintTool.OnChunksCommitted -= OnChunksCommitted;
            UnsubscribeReducerResults();
        }

        private void OnToolChanged(T_ToolTypeCode newTool)
        {
            var active = newTool == T_ToolTypeCode.ChunkEditor;
            SetVisible(active);
            if (active)
                PopulateAll();
        }

        // === Population ===

        private void PopulateAll()
        {
            PopulateEmpireIdentity();
            PopulateWatchtowerList();

            // Only refresh map visuals when actually in ChunkEditor mode
            if (T_ToolManager.Instance != null && T_ToolManager.Instance.ToolIsSelected(T_ToolTypeCode.ChunkEditor))
            {
                T_TerritoryOverlay.Instance?.RefreshView();
                RefreshEmpireMap();
            }
        }

        private void PopulateEmpireIdentity()
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null)
            {
                SetContentVisible(false);
                SetStatus("No connection");
                return;
            }

            var npcEmpire = globalConn.Db.EmpireState.Iter()
                .FirstOrDefault(e => e.OwnerType == Global.EmpireOwnerType.Npc);

            if (npcEmpire == null)
            {
                SetContentVisible(false);
                SetStatus("No NPC empire found. Place watchtowers first.");
                _npcEmpireEntityId = 0;
                return;
            }

            _npcEmpireEntityId = npcEmpire.EntityId;
            SetContentVisible(true);

            if (EmpireNameInput != null)
                EmpireNameInput.SetTextWithoutNotify(npcEmpire.Name ?? "");

            var emblem = globalConn.Db.EmpireEmblemState.EntityId.Find(_npcEmpireEntityId);
            PopulateColorDropdowns(globalConn, emblem);
            PopulateIconShapeCarousels(emblem);

            SetStatus($"Empire: {npcEmpire.Name} (id={_npcEmpireEntityId})");
        }

        private void SetContentVisible(bool visible)
        {
            if (EmpireContentRoot != null)
                EmpireContentRoot.SetActive(visible);
        }

        private void PopulateColorDropdowns(Global.DbConnection globalConn, Global.EmpireEmblemState emblem)
        {
            var allColors = globalConn.Db.EmpireColorDesc.Iter().ToList();

            if (PrimaryColorDropdown != null)
            {
                var primaryColors = allColors.Where(c => !c.Color2Argb.HasValue).ToList();
                _primaryColorIds.Clear();
                PrimaryColorDropdown.ClearOptions();
                var options = new List<TMP_Dropdown.OptionData>();
                int selectIdx = 0;
                foreach (var c in primaryColors)
                {
                    _primaryColorIds.Add(c.Id);
                    var hex = ColorUtility.ToHtmlStringRGB(c.ColorArgb.ToColorARGB());
                    options.Add(new TMP_Dropdown.OptionData($"<color=#{hex}>#{hex}</color>"));
                    if (emblem != null && c.Id == emblem.Color1Id)
                        selectIdx = options.Count - 1;
                }
                PrimaryColorDropdown.AddOptions(options);
                if (_primaryColorIds.Count > 0)
                {
                    PrimaryColorDropdown.SetValueWithoutNotify(selectIdx);
                    _selectedPrimaryColorId = _primaryColorIds[selectIdx];
                }
            }

            if (SecondaryColorDropdown != null)
            {
                var secondaryColors = allColors.Where(c => c.Color2Argb.HasValue).ToList();
                _secondaryColorIds.Clear();
                SecondaryColorDropdown.ClearOptions();
                var options = new List<TMP_Dropdown.OptionData>();
                int selectIdx = 0;
                foreach (var c in secondaryColors)
                {
                    _secondaryColorIds.Add(c.Id);
                    var hex1 = ColorUtility.ToHtmlStringRGB(c.ColorArgb.ToColorARGB());
                    var hex2 = ColorUtility.ToHtmlStringRGB(c.Color2Argb.Value.ToColorARGB());
                    options.Add(new TMP_Dropdown.OptionData($"<color=#{hex1}>#{hex1}</color> <color=#{hex2}>#{hex2}</color>"));
                    if (emblem != null && c.Id == emblem.Color2Id)
                        selectIdx = options.Count - 1;
                }
                SecondaryColorDropdown.AddOptions(options);
                if (_secondaryColorIds.Count > 0)
                {
                    SecondaryColorDropdown.SetValueWithoutNotify(selectIdx);
                    _selectedSecondaryColorId = _secondaryColorIds[selectIdx];
                }
            }
        }

        private void PopulateIconShapeCarousels(Global.EmpireEmblemState emblem)
        {
            var allIcons = new List<BitCraft.Spacetime.EmpireIconDesc>();
            if (T_WorldControllerConnection.SpacetimeDbNetworkManager?.RegionConnections != null)
            {
                var regionConn = T_WorldControllerConnection.SpacetimeDbNetworkManager.RegionConnections.Values.FirstOrDefault();
                if (regionConn?.Connection is BitCraft.Spacetime.DbConnection db)
                    allIcons = db.Db.EmpireIconDesc.Iter().ToList();
            }

            var empireIconFont = Resources.Load<FontAsset>("Fonts/Icons/EmpireIcons SDF");

            if (IconCarousel != null)
            {
                var items = new List<CarouselItem>();
                int selectIdx = 0;
                var icons = allIcons.Where(i => !i.IsShape).ToList();
                for (int idx = 0; idx < icons.Count; idx++)
                {
                    var icon = icons[idx];
                    var ch = StaticDataHelper.UnicodeStringToChar(icon.IconUnicode);
                    items.Add(new CarouselItem
                    {
                        Id = icon.Id,
                        Label = ch.ToString(),
                        Texture = T_BuildingPlacementPanel.ExtractGlyphTexture(empireIconFont, icon.IconUnicode)
                    });
                    if (emblem != null && icon.Id == emblem.IconId)
                        selectIdx = idx;
                }
                IconCarousel.SetItems(items);
                if (items.Count > 0)
                    IconCarousel.SetSelectedIndex(selectIdx);
                _selectedIconId = IconCarousel.GetSelectedId();
            }

            if (ShapeCarousel != null)
            {
                var items = new List<CarouselItem>();
                int selectIdx = 0;
                var shapes = allIcons.Where(i => i.IsShape).ToList();
                for (int idx = 0; idx < shapes.Count; idx++)
                {
                    var shape = shapes[idx];
                    var ch = StaticDataHelper.UnicodeStringToChar(shape.IconUnicode);
                    items.Add(new CarouselItem
                    {
                        Id = shape.Id,
                        Label = ch.ToString(),
                        Texture = T_BuildingPlacementPanel.ExtractGlyphTexture(empireIconFont, shape.IconUnicode)
                    });
                    if (emblem != null && shape.Id == emblem.ShapeId)
                        selectIdx = idx;
                }
                ShapeCarousel.SetItems(items);
                if (items.Count > 0)
                    ShapeCarousel.SetSelectedIndex(selectIdx);
                _selectedShapeId = ShapeCarousel.GetSelectedId();
            }
        }

        // === Watchtower List ===

        private void PopulateWatchtowerList()
        {
            if (WatchtowerDropdown == null) return;

            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null || _npcEmpireEntityId == 0)
            {
                WatchtowerDropdown.ClearOptions();
                _watchtowerEntityIds.Clear();
                return;
            }

            WatchtowerDropdown.ClearOptions();
            _watchtowerEntityIds.Clear();

            var nodes = globalConn.Db.EmpireNodeState.EmpireEntityId
                .Filter(_npcEmpireEntityId)
                .OrderBy(n => n.EntityId)
                .ToList();

            var options = new List<TMP_Dropdown.OptionData>();
            foreach (var node in nodes)
            {
                _watchtowerEntityIds.Add(node.EntityId);
                var chunkCount = globalConn.Db.EmpireChunkState.WatchtowerEntityId
                    .Filter(node.EntityId).Count();
                options.Add(new TMP_Dropdown.OptionData($"#{node.EntityId} ({chunkCount}ch)"));
            }

            WatchtowerDropdown.AddOptions(options);
            if (_watchtowerEntityIds.Count > 0)
            {
                WatchtowerDropdown.SetValueWithoutNotify(0);
                SyncSelectedWatchtower();
            }

            UpdateWatchtowerInfo();
        }

        private void SyncSelectedWatchtower()
        {
            if (_watchtowerEntityIds.Count == 0) return;
            var idx = WatchtowerDropdown != null ? WatchtowerDropdown.value : 0;
            if (idx >= 0 && idx < _watchtowerEntityIds.Count && T_TerritoryOverlay.Instance != null)
                T_TerritoryOverlay.Instance.SelectedWatchtowerEntityId = _watchtowerEntityIds[idx];
        }

        private void UpdateWatchtowerInfo()
        {
            if (WatchtowerInfoLabel == null) return;

            if (_watchtowerEntityIds.Count == 0)
            {
                WatchtowerInfoLabel.text = "No watchtowers";
                return;
            }

            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null) return;

            var idx = WatchtowerDropdown != null ? WatchtowerDropdown.value : 0;
            if (idx < 0 || idx >= _watchtowerEntityIds.Count) return;

            var entityId = _watchtowerEntityIds[idx];
            var node = globalConn.Db.EmpireNodeState.EntityId.Find(entityId);
            if (node == null)
            {
                WatchtowerInfoLabel.text = "Node not found";
                return;
            }

            var chunkCount = globalConn.Db.EmpireChunkState.WatchtowerEntityId
                .Filter(entityId).Count();

            WatchtowerInfoLabel.text =
                $"Entity: {node.EntityId}\n" +
                $"Chunk Index: {node.ChunkIndex}\n" +
                $"Energy: {node.Energy}\n" +
                $"Upkeep: {node.Upkeep}\n" +
                $"Active: {node.Active}\n" +
                $"Territory: {chunkCount} chunks";
        }

        // === UI Hooks ===

        public void OnWatchtowerDropdownChanged()
        {
            SyncSelectedWatchtower();
            UpdateWatchtowerInfo();
        }

        /// <summary>
        /// Select a watchtower by entity ID (used by eyedropper in the paint tool).
        /// </summary>
        public void SelectWatchtower(ulong watchtowerEntityId)
        {
            var idx = _watchtowerEntityIds.IndexOf(watchtowerEntityId);
            if (idx < 0) return;

            if (WatchtowerDropdown != null)
                WatchtowerDropdown.value = idx;

            SyncSelectedWatchtower();
            UpdateWatchtowerInfo();
        }

        /// <summary>
        /// Toggle the shader-based empire map overlay on/off.
        /// </summary>
        public void ToggleEmpireMap(bool enabled)
        {
            var renderer = GlobalWorldMapRenderer.Instance;
            if (renderer != null && renderer.EmpireRend_Data != null)
                renderer.EmpireRend_Data.enabled = enabled;
        }

        /// <summary>
        /// Re-read empire data from DB and update the shader empire map renderer.
        /// Also populates land chunk data needed for paint validation.
        /// </summary>
        public void RefreshEmpireMap()
        {
            if (T_NoiseAreaTool.Instance != null)
                T_NoiseAreaTool.Instance.ShowExistingEmpires();
        }

        public void OnPrimaryColorChanged()
        {
            if (PrimaryColorDropdown != null && _primaryColorIds.Count > 0)
                _selectedPrimaryColorId = _primaryColorIds[PrimaryColorDropdown.value];
        }

        public void OnSecondaryColorChanged()
        {
            if (SecondaryColorDropdown != null && _secondaryColorIds.Count > 0)
                _selectedSecondaryColorId = _secondaryColorIds[SecondaryColorDropdown.value];
        }

        public void OnIconChanged()
        {
            if (IconCarousel != null)
                _selectedIconId = IconCarousel.GetSelectedId();
        }

        public void OnShapeChanged()
        {
            if (ShapeCarousel != null)
                _selectedShapeId = ShapeCarousel.GetSelectedId();
        }

        public void SaveEmpireChanges()
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null)
            {
                SetStatus("No connection");
                return;
            }

            if (_npcEmpireEntityId == 0)
            {
                SetStatus("No NPC empire to save");
                return;
            }

            // Rename if changed
            var newName = EmpireNameInput != null ? EmpireNameInput.text.Trim() : "";
            var currentEmpire = globalConn.Db.EmpireState.EntityId.Find(_npcEmpireEntityId);
            if (!string.IsNullOrEmpty(newName) && currentEmpire != null && newName != currentEmpire.Name)
            {
                void OnRenameResult(Global.ReducerEventContext ctx, ulong entityId, string name)
                {
                    globalConn.Reducers.OnAdminRenameEmpireEntity -= OnRenameResult;
                    if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                        SetStatus($"Rename failed: {reason}");
                    else
                        SetStatus($"Renamed to '{name}'");
                }

                globalConn.Reducers.OnAdminRenameEmpireEntity += OnRenameResult;
                globalConn.Reducers.AdminRenameEmpireEntity(_npcEmpireEntityId, newName);
            }

            // Read current values directly from controls
            var iconId = IconCarousel != null ? IconCarousel.GetSelectedId() : _selectedIconId;
            var shapeId = ShapeCarousel != null ? ShapeCarousel.GetSelectedId() : _selectedShapeId;
            var color1Id = PrimaryColorDropdown != null && _primaryColorIds.Count > 0
                ? _primaryColorIds[PrimaryColorDropdown.value]
                : _selectedPrimaryColorId;
            var color2Id = SecondaryColorDropdown != null && _secondaryColorIds.Count > 0
                ? _secondaryColorIds[SecondaryColorDropdown.value]
                : _selectedSecondaryColorId;

            void OnEmblemResult(Global.ReducerEventContext ctx, ulong empireEntityId, int rIconId, int rShapeId, int rColor1Id, int rColor2Id)
            {
                globalConn.Reducers.OnAdminChangeEmpireEmblem -= OnEmblemResult;
                if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                    SetStatus($"Emblem save failed: {reason}");
                else
                    SetStatus("Saved emblem changes");
            }

            globalConn.Reducers.OnAdminChangeEmpireEmblem += OnEmblemResult;
            globalConn.Reducers.AdminChangeEmpireEmblem(
                _npcEmpireEntityId,
                iconId,
                shapeId,
                color1Id,
                color2Id
            );

            SetStatus("Saving...");
        }

        /// <summary>
        /// UI hook: fills unclaimed land chunks by assigning them to the nearest empire in the coverage tree.
        /// Refreshes the game empire renderer after filling.
        /// </summary>
        public void FillUnclaimedChunksHook()
        {
            var coverage = CoverageDistribution.Instance;
            if (coverage?.EmpireTree == null || coverage.EmpireTree.AllNodes.Count == 0)
            {
                SetStatus("No empire tree data. Run Coverage generation first.");
                return;
            }

            coverage.FillUnclaimedLandChunks();

            // Refresh renderer if it's showing
            T_NoiseAreaTool.Instance?.UpdateGameEmpireRenderer();
            SetStatus("Filled unclaimed land chunks");
        }

        public void RefreshFromDb()
        {
            PopulateAll();
            SetStatus("Refreshed from DB");
        }

        public void ShowEmpiresOnMap()
        {
            RefreshEmpireMap();
            SetStatus("Empire territories shown on map");
        }

        // === Event Handlers ===

        private void OnChunksCommitted(int count)
        {
            SetStatus($"Committed {count} chunks, saving…");
        }

        private void SubscribeReducerResults()
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null) return;
            globalConn.Reducers.OnAdminAssignEmpireChunks += OnAssignResult;
            globalConn.Reducers.OnAdminUnassignEmpireChunks += OnUnassignResult;
        }

        private void UnsubscribeReducerResults()
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null) return;
            globalConn.Reducers.OnAdminAssignEmpireChunks -= OnAssignResult;
            globalConn.Reducers.OnAdminUnassignEmpireChunks -= OnUnassignResult;
        }

        private void OnAssignResult(Global.ReducerEventContext ctx, List<ulong> chunkIndexes, ulong watchtowerEntityId)
        {
            if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                SetStatus($"Assign failed: {reason}");
            else
            {
                SetStatus($"Assigned {chunkIndexes.Count} chunks to #{watchtowerEntityId}");
                UpdateWatchtowerInfo();
                RefreshEmpireMap();
            }
        }

        private void OnUnassignResult(Global.ReducerEventContext ctx, List<ulong> chunkIndexes)
        {
            if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                SetStatus($"Unassign failed: {reason}");
            else
            {
                SetStatus($"Unassigned {chunkIndexes.Count} chunks");
                UpdateWatchtowerInfo();
                RefreshEmpireMap();
            }
        }

        private void SetStatus(string msg)
        {
            if (StatusLabel != null)
                StatusLabel.text = msg;
            Debug.Log($"[NpcEmpireEditor] {msg}");
        }
    }
}