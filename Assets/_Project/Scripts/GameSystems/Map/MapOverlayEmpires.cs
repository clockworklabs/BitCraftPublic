using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using BitCraft;
using BitCraft.Spacetime;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using UnityEngine.Experimental.Rendering;
using System.Threading;
using Global = BitCraft.Global;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MapOverlayEmpires : MonoBehaviour
{
    // NOTE: DEPRECATED + DISABLED BUT RETAINED FOR REFERENCE 

    //There's a lot of commented out code here which can be used as a reference when implementing other overlays.
    //Commented out features include:
    //- Restricting overlays based on player's exploration state (see `//if (IsKnownChunk` and loop in ExplorationChunksState_OnUpdate)
    //- Updating overlays on a non-main thread (see `//Multithreading` sections)

    const int MAX_EMPIRES = 1024; //If you increase this value you need to increase array sizes in MapOverlayEmpires.shader
    const int INDEX_UNCLAIMED = 0;
    const int INDEX_CONTESTED = 1;

    public Color32 ColorUnclaimed = new Color32(0, 0, 0, 0);
    public Color32 ColorContested = new Color32(127, 127, 127, 255);

    public Renderer _Renderer { get; private set; }
    private int WorldChunkWidth;
    private int WorldChunkHeight;

    private Texture2D OverlayTexture;
    private Texture2D ExploredChunksTexture;
    private Texture2D ColorLookupTexture;
    private ushort[] OverlayPixels;
    private byte[] ExploredChunksPixels;
    private Color[] ColorLookupPixels;

    //MouseOver animation is handled in shader
    private float[] MouseOverTimestamps; //Positive value == timestamp when mouse left empire, negative value == timestamp when mouse entered empire
    private int CurMouseOverEmpire;

    private Dictionary<ulong, ushort> EmpireIdToIndex = new Dictionary<ulong, ushort>(MAX_EMPIRES / 4);
    private ConcurrentQueue<(ChunkCoordinates chunk, ushort empireIndex)> PendingQueue = new ConcurrentQueue<(ChunkCoordinates chunk, ushort empireIndex)>();
    private bool IsUpdatingTexture;
    private bool WasTextureChanged;
    private bool WereExploredChunksUpdated;
    private bool WereColorsUpdated;

    private object LockOcject = new object();
    private SemaphoreSlim UpdateSemaphore;
    private object UpdateLockObject = new object();

    private void Awake()
    {
        EmpireIdToIndex.Add(INDEX_UNCLAIMED, INDEX_UNCLAIMED); //Unclaimed
        EmpireIdToIndex.Add(INDEX_CONTESTED, INDEX_CONTESTED); //Contested

        ColorLookupPixels = new Color[MAX_EMPIRES];
        ColorLookupPixels[INDEX_UNCLAIMED] = ColorUnclaimed; //Unclaimed
        ColorLookupPixels[INDEX_CONTESTED] = ColorContested; //Contested

        MouseOverTimestamps = new float[MAX_EMPIRES];

        _Renderer = GetComponent<Renderer>();
    }

    private void OnDestroy()
    {
        SpacetimeService.global.Db.EmpireState.OnInsert -= EmpireState_OnInsert;
        SpacetimeService.global.Db.EmpireState.OnDelete -= EmpireState_OnDelete;
        SpacetimeService.global.Db.EmpireEmblemState.OnUpdate -= EmpireEmblemState_OnUpdate;

        SpacetimeService.global.Db.EmpireChunkState.OnInsert -= EmpireChunkState_OnInsert;
        SpacetimeService.global.Db.EmpireChunkState.OnUpdate -= EmpireChunkState_OnUpdate;
        SpacetimeService.global.Db.EmpireChunkState.OnDelete -= EmpireChunkState_OnDelete;

        SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= ExplorationChunksState_OnUpdate;
    }



    public void Init()
    {
        if (OverlayTexture == null)
        {
            // TODO: We may eventually want to do something intelligent here
            // based on actual chunks needed, rather than all the possible chunks
            // that the TerrainIndex can hold
            CreateDataTexture(TerrainChunkState.MaxNumChunkWidth, TerrainChunkState.MaxNumChunkHeight);

            //Multithreading isn't needed if we only use 1px / chunk
            //Thread t = new Thread(TextureUpdaterLoop);
            //t.IsBackground = true;
            //t.Name = "Empire map overlay";
            //t.Start();

            UpdateExploredChunks(SpacetimeService.conn.Db.ExplorationChunksStateV2.EntityId.Find(Player.LocalEntityId));
            foreach (var es in SpacetimeService.global.Db.EmpireState.Iter())
            {
                EmpireState_OnInsert(null, es);
            }
            foreach (var ecs in SpacetimeService.global.Db.EmpireChunkState.Iter())
            {
                EmpireChunkState_OnInsert(null, ecs);
            }

            SpacetimeService.global.Db.EmpireState.OnInsert += EmpireState_OnInsert;
            SpacetimeService.global.Db.EmpireState.OnDelete += EmpireState_OnDelete;
            SpacetimeService.global.Db.EmpireEmblemState.OnUpdate += EmpireEmblemState_OnUpdate;

            SpacetimeService.global.Db.EmpireChunkState.OnInsert += EmpireChunkState_OnInsert;
            SpacetimeService.global.Db.EmpireChunkState.OnUpdate += EmpireChunkState_OnUpdate;
            SpacetimeService.global.Db.EmpireChunkState.OnDelete += EmpireChunkState_OnDelete;

            SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate += ExplorationChunksState_OnUpdate;
        }
    }

    private void CreateDataTexture(int worldChunkWidth, int worldChunkHeight)
    {
        WorldChunkWidth = worldChunkWidth;
        WorldChunkHeight = worldChunkHeight;
        //var textureWidth = TerrainChunkState.Width * worldChunkWidth;
        //var textureHeight = TerrainChunkState.Height * worldChunkHeight;
        var textureWidth = worldChunkWidth;
        var textureHeight = worldChunkHeight;
        OverlayTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RG16, false, true, true); //R16 doesn't work well
        OverlayTexture.anisoLevel = 1;
        OverlayTexture.filterMode = FilterMode.Point;
        OverlayPixels = new ushort[textureWidth * textureHeight];

        ExploredChunksTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.R8, false, true, true);
        ExploredChunksTexture.anisoLevel = 1;
        ExploredChunksTexture.filterMode = FilterMode.Point;
        ExploredChunksPixels = new byte[textureWidth * textureHeight];

        ColorLookupTexture = new Texture2D(MAX_EMPIRES, 1, TextureFormat.RGBA32, false, true, true);
        ColorLookupTexture.anisoLevel = 1;
        ColorLookupTexture.filterMode = FilterMode.Point;

        WasTextureChanged = true;
        WereExploredChunksUpdated = true;
        WereColorsUpdated = true;
        ApplyOverlayTexture();
        ApplyExploredChunksTexture();
        ApplyColorLookupTexture();

        _Renderer.material.SetTexture("_MapTexture", OverlayTexture);
        _Renderer.material.SetTexture("_ExploredChunksTexture", ExploredChunksTexture);
        _Renderer.material.SetColorArray("_ColorLookupArray", ColorLookupPixels);
        _Renderer.material.SetFloatArray("_MouseOverTimestamps", MouseOverTimestamps);
    }



    #region Events
    private void EmpireState_OnInsert(Global.EventContext dbEvent, Global.EmpireState insertedValue)
    {
        if (!EmpireIdToIndex.ContainsKey(insertedValue.EntityId)) //Can happen if EmpireChunkStates get added first
        {
            var index = (ushort)EmpireIdToIndex.Count;
            EmpireIdToIndex.Add(insertedValue.EntityId, index);
            var empireColor = insertedValue.Color1;
            ColorLookupPixels[index] = empireColor;
            WereColorsUpdated = true;
        }
    }

    private void EmpireEmblemState_OnUpdate(Global.EventContext dbEvent, Global.EmpireEmblemState oldValue, Global.EmpireEmblemState newValue)
    {
        if (oldValue.Color1Id != newValue.Color1Id)
        {
            var index = EmpireIdToIndex[newValue.EntityId];
            var empireColor = SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(newValue.Color1Id).ColorArgb.ToColorARGB();
            ColorLookupPixels[index] = empireColor;
            WereColorsUpdated = true;
        }
    }

    private void EmpireState_OnDelete(Global.EventContext dbEvent, Global.EmpireState deletedValue)
    {
        //TODO recycle index
    }


    private void EmpireChunkState_OnInsert(Global.EventContext dbEvent, Global.EmpireChunkState insertedValue)
    {
        var chunk = TerrainChunkState.ChunkCoordinatesFromChunkIndex(insertedValue.ChunkIndex);
        //if (IsKnownChunk(chunk))
        {
            var index = GetEmpireIndex(insertedValue);
            EnqueueChunkUpdate(chunk, index);
        }
    }

    private void EmpireChunkState_OnUpdate(Global.EventContext dbEvent, Global.EmpireChunkState oldValue, Global.EmpireChunkState newValue)
    {
        var chunk = TerrainChunkState.ChunkCoordinatesFromChunkIndex(newValue.ChunkIndex);
        //if (IsKnownChunk(chunk))
        {
            var index = GetEmpireIndex(newValue);
            EnqueueChunkUpdate(chunk, index);
        }
    }

    private void EmpireChunkState_OnDelete(Global.EventContext dbEvent, Global.EmpireChunkState deletedValue)
    {
        var chunk = TerrainChunkState.ChunkCoordinatesFromChunkIndex(deletedValue.ChunkIndex);
        //if (IsKnownChunk(chunk))
        {
            EnqueueChunkUpdate(chunk, 0);
        }
    }


    private void ExplorationChunksState_OnUpdate(EventContext dbEvent, ExplorationChunksStateV2 oldValue, ExplorationChunksStateV2 newValue)
    {
        if (newValue.EntityId == Player.LocalEntityId && newValue.ExploredChunksCount > oldValue.ExploredChunksCount)
        {
            UpdateExploredChunks(newValue);
            //for (int i = oldValue.Chunks.Count; i < newValue.Chunks.Count; i++) //Assumes new chunks are added at the end
            //{
            //    var ecs = SpacetimeService.conn.Db.EmpireChunkState.ChunkIndex.Find(newValue.Chunks[i].ChunkIndex);
            //    if (ecs != null)
            //    {
            //        EmpireChunkState_OnUpdate(null, ecs, null);
            //    }
            //}
        }
    }
    #endregion



    private bool IsKnownChunk(ChunkCoordinates chunk)
    {
        int index = ChunkCoordinatesToTextureIndex(chunk);
        if (index < 0 | index >= ExploredChunksPixels.Length)
        {
            return false;
        }
        return ExploredChunksPixels[index] != 0;
    }

    private void EnqueueChunkUpdate(ChunkCoordinates chunk, ushort empireIndex)
    {
        int index = ChunkCoordinatesToTextureIndex(chunk);
        OverlayPixels[index] = empireIndex;
        WasTextureChanged = true;

        //Multithreading isn't needed if we only use 1px / chunk
        //PendingQueue.Enqueue((chunk, empireIndex));
        //if (PendingQueue.Count == 1)
        //{
        //    lock (UpdateLockObject)
        //    {
        //        if (UpdateSemaphore != null)
        //        {
        //            UpdateSemaphore.Release();
        //            UpdateSemaphore = null;
        //        }
        //    }
        //}
    }

    private ushort GetEmpireIndex(Global.EmpireChunkState empireChunk)
    {
        var empireEntityId = empireChunk.EmpireEntityId;
        if (empireEntityId == 0)
        {
            return INDEX_UNCLAIMED;
        }
        else
        {
            if (!EmpireIdToIndex.TryGetValue(empireEntityId, out var index))
            {
                EmpireState_OnInsert(null, SpacetimeService.global.Db.EmpireState.EntityId.Find(empireEntityId));
                index = EmpireIdToIndex[empireEntityId];
            }
            return index;
        }
    }

    private void UpdateExploredChunks(ExplorationChunksStateV2 exp)
    {
        //Assumes previously-explored chunks can't be un-explored
        foreach (var chunk in exp.ExploredChunks)
        {
            int index = ChunkCoordinatesToTextureIndex(chunk);
            ExploredChunksPixels[index] = 1;
        }
        WereExploredChunksUpdated = true;
    }

    private int ChunkCoordinatesToTextureIndex(ChunkCoordinates chunk)
    {
        int index = chunk.Z * WorldChunkWidth + chunk.X;
        return index;
    }



    public void Update()
    {
        ApplyOverlayTexture();
        ApplyExploredChunksTexture();
        ApplyColorLookupTexture();

        if (CameraController.Instance.ShowingMap)
        {
            var worldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            var lht = LargeHexTile.FromPosition(worldPos, Dimensions.CurrentDimensionId);
            var ecs = SpacetimeService.global.Db.EmpireChunkState.ChunkIndex.Find(lht.ChunkCoordinates.ChunkIndex);
            if (!IsKnownChunk(lht.ChunkCoordinates))
            {
                ecs = null; //Otherwise hovering over unexplored chunks would higlight visible parts of empire that owns it
            }
            var empireEntityId = ecs?.EmpireEntityId ?? 0;

            if (ecs != null && empireEntityId != 0 && Dimensions.IsInBounds(lht))
            {
                int ind = EmpireIdToIndex[empireEntityId];
                if (CurMouseOverEmpire != ind)
                {
                    if (CurMouseOverEmpire > 1)
                    {
                        MouseOverTimestamps[CurMouseOverEmpire] = -Time.timeSinceLevelLoad;
                    }
                    if (ind > 1) //Don't highlight unclaimed and contested areas
                    {
                        MouseOverTimestamps[ind] = Time.timeSinceLevelLoad;
                    }
                    CurMouseOverEmpire = ind;
                    ApplyMouseOverTimestamps();
                }
            }
            else if (CurMouseOverEmpire > 1)
            {
                MouseOverTimestamps[CurMouseOverEmpire] = -Time.timeSinceLevelLoad;
                CurMouseOverEmpire = 0;
                ApplyMouseOverTimestamps();
            }
        }
        else if (CurMouseOverEmpire > 1)
        {
            MouseOverTimestamps[CurMouseOverEmpire] = -Time.timeSinceLevelLoad;
            CurMouseOverEmpire = 0;
            ApplyMouseOverTimestamps();
        }

#if UNITY_EDITOR
        ////Useful for debugging - modifying shader code at runtime resets array parameters
        //_Renderer.material.SetColorArray("_ColorLookupArray", ColorLookupPixels);
        //_Renderer.material.SetFloatArray("_MouseOverTimestamps", MouseOverTimestamps);
#endif
    }

    private void ApplyOverlayTexture()
    {
        if (!IsUpdatingTexture & WasTextureChanged)
        {
            //Multithreading isn't needed if we only use 1px / chunk
            //lock (LockOcject)
            {
                OverlayTexture.SetPixelData(OverlayPixels, 0);
                OverlayTexture.Apply(false, false);
                WasTextureChanged = false;
            }
        }
    }

    private void ApplyExploredChunksTexture()
    {
        if (WereExploredChunksUpdated)
        {
            ExploredChunksTexture.SetPixelData(ExploredChunksPixels, 0);
            ExploredChunksTexture.Apply(false, false);
            WereExploredChunksUpdated = false;
        }
    }

    private void ApplyMouseOverTimestamps()
    {
        _Renderer.material.SetFloatArray("_MouseOverTimestamps", MouseOverTimestamps);
    }

    private void ApplyColorLookupTexture()
    {
        if (WereColorsUpdated)
        {
            _Renderer.material.SetColorArray("_ColorLookupArray", ColorLookupPixels);
            WereColorsUpdated = false;
        }
    }


    //Multithreading isn't needed if we only use 1px / chunk
    /*
    [StructLayout(LayoutKind.Explicit, Size = 64)] //TerrainChunkState.Width (32) * sizeof(ushort) (2) = 64
    struct Block64 { }

    private unsafe void TextureUpdaterLoop()
    {
        Debug.Assert(TerrainChunkState.Width == 32 && Marshal.SizeOf(OverlayPixels[0].GetType()) == 2, "Need to adjust block size"); //See Block64

        ushort* rowPtr = stackalloc ushort[TerrainChunkState.Width]; //A single row (TerrainChunkState.Width x 1) of pixel data
        Block64* block = (Block64*)rowPtr;

        while (this != null)
        {
            if (PendingQueue.TryDequeue(out var update))
            {
                IsUpdatingTexture = true;

                (var chunk, var ind) = update;

                //Initialize a full row
                if (ind != rowPtr[0])
                {
                    for (int i = 0; i < TerrainChunkState.Width; i++)
                    {
                        rowPtr[i] = ind;
                    }
                }

                //Update texture row by row
                lock (LockOcject)
                {
                    fixed (ushort* pixelsPtr = OverlayPixels)
                    {
                        for (int y = 0; y < TerrainChunkState.Height; y++)
                        {
                            int index = (chunk.Z * TerrainChunkState.Height + y) * WorldChunkWidth * TerrainChunkState.Width + chunk.X * TerrainChunkState.Width;
                            var pixelBlockPtr = (Block64*)(pixelsPtr + index);
                            *pixelBlockPtr = *block; //Will be faster than Array.Copy or Buffer.BlockCopy
                        }
                    }

                    WasTextureChanged = true;
                }
            }
            else
            {
                IsUpdatingTexture = false;
                lock (UpdateLockObject)
                {
                    if (PendingQueue.Count != 0) //Make sure nothing got added while waiting on lock
                    {
                        continue;
                    }
                    UpdateSemaphore = new SemaphoreSlim(0, 1);
                }
                UpdateSemaphore.Wait();
            }
        }
    }//*/
}