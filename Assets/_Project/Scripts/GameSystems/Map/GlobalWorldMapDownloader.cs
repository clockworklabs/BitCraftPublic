using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace BitCraft
{
    public static class GlobalWorldMapDownloader
    {
        private static CancellationTokenSource _downloadCancellation;

        // One map update at a time. Each update decodes a full map into managed memory, and running all three at
        // login stacks those peaks. The Mono heap never shrinks, so that peak stays for the whole session.
        private static readonly SemaphoreSlim _mapUpdateGate = new SemaphoreSlim(1, 1);

        private static int _downloadDelayBetweenLoopSeconds_Terrain = 600_000;
        private static int _downloadDelayBetweenLoopSeconds_Resource = 600_000;
        private static int _downloadDelayBetweenLoopSeconds_Empire = 1_000;

        const string TerrainMapDataFileName = "TerrainMap_v1.gwm";
        const string ResourceMapDataFileName = "ResourceMap_v1.gwm";
        const string EmpireMapDataFileName = "EmpireMap_v1.gwm";

        public static DateTimeOffset? _lastUpdated_Terrain;
        public static DateTimeOffset? _lastUpdated_Resource;
        public static DateTimeOffset? _lastUpdated_Empire;

        public static string MapFilesURL_Override = null;

        public static string MapFilesURL
        {
            get
            {

                //ensure url structured correctly
                var mapFilesURL = MapFilesURL_Override ?? Config.WorldMapFilesURL;
                var useLocalFiles = UseLocalWorldMapFiles;

                //for URLS and not local paths
                if (!useLocalFiles &&
                    !mapFilesURL.EndsWith("/"))
                {
                    mapFilesURL += "/";
                }

                return mapFilesURL;
            }
        }

        //if we're using override, check if override is empty; otherwise fallback to config
        public static bool UseLocalWorldMapFiles => MapFilesURL_Override != null
            ? string.IsNullOrEmpty(MapFilesURL_Override)
            : Config.UseLocalWorldMapFiles;

        public static void Init()
        {
            Stop();
            _downloadCancellation = new CancellationTokenSource();
            var cancellationToken = _downloadCancellation.Token;
            var renderer = GlobalWorldMapRenderer.Instance;
            var mapFilesURL = MapFilesURL;
            var useLocalFiles = UseLocalWorldMapFiles;
            _lastUpdated_Terrain = null;
            _lastUpdated_Resource = null;
            _lastUpdated_Empire = null;

            _ = RunDownloaderLoop(GlobalMapDataTypeCode.Terrain,
                _downloadDelayBetweenLoopSeconds_Terrain, renderer, mapFilesURL, useLocalFiles, cancellationToken);
            _ = RunDownloaderLoop(GlobalMapDataTypeCode.Resource,
                _downloadDelayBetweenLoopSeconds_Resource, renderer, mapFilesURL, useLocalFiles, cancellationToken);
            _ = RunDownloaderLoop(GlobalMapDataTypeCode.Empire,
                _downloadDelayBetweenLoopSeconds_Empire, renderer, mapFilesURL, useLocalFiles, cancellationToken);
        }

        public static void Stop()
        {
            _downloadCancellation?.Cancel();
            _downloadCancellation?.Dispose();
            _downloadCancellation = null;
        }

        private static async Task RunDownloaderLoop(GlobalMapDataTypeCode mapType, int delayWait,
            GlobalWorldMapRenderer renderer, string mapFilesURL, bool useLocalFiles, CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested && renderer != null)
                {
                    await _mapUpdateGate.WaitAsync(cancellationToken);
                    try
                    {
                        switch (mapType)
                        {
                            case GlobalMapDataTypeCode.Terrain:
                                await UpdateTerrainMap(renderer, mapFilesURL, useLocalFiles, cancellationToken);
                                break;

                            case GlobalMapDataTypeCode.Resource:
                                await UpdateResourceMap(renderer, mapFilesURL, useLocalFiles, cancellationToken);
                                break;

                            case GlobalMapDataTypeCode.Empire:
                                await UpdateEmpireMap(renderer, mapFilesURL, useLocalFiles, cancellationToken);
                                break;
                        }
                    }
                    finally
                    {
                        _mapUpdateGate.Release();
                    }

                    await Task.Delay(delayWait, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // A full logout or a new map session stops these loops.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private static async Task UpdateTerrainMap(GlobalWorldMapRenderer worldMapRenderer,
            string mapFilesURL, bool useLocalFiles, CancellationToken cancellationToken)
        {
            var terrainMapData = await LoadMapDataFromURL(GlobalMapDataTypeCode.Terrain, $"{mapFilesURL}{TerrainMapDataFileName}", useLocalFiles, _lastUpdated_Terrain);
            if (cancellationToken.IsCancellationRequested || worldMapRenderer == null || terrainMapData == null) { return; }

            _lastUpdated_Terrain = terrainMapData.LastUpdated;
            worldMapRenderer.UpdateTransform();
            await worldMapRenderer.UpdateTerrainMapData(terrainMapData as GlobalTerrainMapData);
        }

        private static async Task UpdateResourceMap(GlobalWorldMapRenderer worldMapRenderer,
            string mapFilesURL, bool useLocalFiles, CancellationToken cancellationToken)
        {
            var resourceMapData = await LoadMapDataFromURL(GlobalMapDataTypeCode.Resource, $"{mapFilesURL}{ResourceMapDataFileName}", useLocalFiles, _lastUpdated_Resource);
            if (cancellationToken.IsCancellationRequested || worldMapRenderer == null || resourceMapData == null) { return; }

            _lastUpdated_Resource = resourceMapData.LastUpdated;
            worldMapRenderer.UpdateTransform();
            await worldMapRenderer.UpdateResourceMapData(resourceMapData as GlobalResourceMapData);
        }

        private static async Task<bool> UpdateEmpireMap(GlobalWorldMapRenderer worldMapRenderer,
            string mapFilesURL, bool useLocalFiles, CancellationToken cancellationToken)
        {
            var empireMapData = await LoadMapDataFromURL(GlobalMapDataTypeCode.Empire, $"{mapFilesURL}{EmpireMapDataFileName}", useLocalFiles, _lastUpdated_Empire);
            if (cancellationToken.IsCancellationRequested || worldMapRenderer == null || empireMapData == null) { return false; }

            _lastUpdated_Empire = empireMapData.LastUpdated;
            worldMapRenderer.UpdateTransform();
            return await worldMapRenderer.UpdateEmpireMapData(empireMapData as GlobalEmpireMapData);
        }

        private static async Task<GlobalMapData> LoadMapDataFromURL(
            GlobalMapDataTypeCode expectedMapType,
            string path,
            bool isLocal,
            DateTimeOffset? lastUpdated)
        {
            byte[] rawBytes = null;

            if (isLocal)
            {
                var fullPath = Path.Combine(FileManager.PersistentDataPath, path);
                if (File.Exists(fullPath))
                {
                    // check timestamp
                    var info = new FileInfo(fullPath);
                    var writeTime = info.LastWriteTimeUtc;

                    // Debug.Log($"Write time {writeTime:HH:mm:ss} <=? {lastUpdated:HH:mm:ss}");
                    if (lastUpdated.HasValue && writeTime <= lastUpdated.Value)
                    {
                        // Debug.Log("Local map file not changed; skipping load");
                        return null;
                    }

                    lastUpdated = writeTime;

                    try
                    {
                        rawBytes = await File.ReadAllBytesAsync(fullPath).ConfigureAwait(false);
                    }
                    catch (IOException e)
                    {
                        if (e.Message.StartsWith("Sharing violation")) //Can get sharing violation when WMC writes map data at the same time we're trying to read it
                        {
                            await Task.Delay(500);
                            return await LoadMapDataFromURL(expectedMapType, path, isLocal, lastUpdated);
                        }
                        throw;
                    }
                }
                else
                {
                    Debug.LogError($"Local map file not found: {fullPath}");
                    return null;
                }
            }
            else
            {
                using var headReq = UnityWebRequest.Head(path);
                try
                {
                    await SendWebRequestAsync(headReq);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Downloader] HEAD failed for {path}: {e.Message}");
                    return null;
                }

                //check last modified
                var lm = headReq.GetResponseHeader("Last-Modified");
                if (DateTimeOffset.TryParse(lm, out var serverMod) &&
                    lastUpdated.HasValue && serverMod <= lastUpdated.Value)
                {
                    //no updates
                    //Debug.Log($"[Downloader] Server LM {serverMod} <= Client LM {lastUpdated.Value}, skipping load");
                    return null;
                }

                lastUpdated = DateTimeOffset.TryParse(lm, out var parsed)
                    ? parsed
                    : lastUpdated;

                using var getReq = UnityWebRequest.Get(path);
                try
                {
                    await SendWebRequestAsync(getReq);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Downloader] GET failed for {path}: {e.Message}");
                    return null;
                }

                rawBytes = getReq.downloadHandler.data;
                if (rawBytes == null || rawBytes.Length == 0)
                {
                    Debug.LogError("Map download returned empty payload.");
                    return null;
                }
            }

            if (rawBytes == null || rawBytes.Length == 0)
            {
                Debug.LogError("Map file was empty or could not be read.");
                return null;
            }

            try
            {
                return await Task.Run(() =>
                {
                    // Keep both lazy gzip reads and deserialization on the worker.
                    using var memoryStream = new MemoryStream(rawBytes);
                    using var gzipStream = new GZipStream(memoryStream, CompressionMode.Decompress);
                    // Buffer primitive reads to avoid gzip's per-hex single-byte allocations.
                    using var bufferedStream = new BufferedStream(gzipStream, 64 * 1024);

                    return DeserializeMapData(
                        expectedMapType,
                        path,
                        lastUpdated,
                        bufferedStream);
                });
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to deserialize map data: {e}");
                return null;
            }
        }

        private static GlobalMapData DeserializeMapData(
            GlobalMapDataTypeCode expectedMapType,
            string path,
            DateTimeOffset? lastUpdated,
            Stream mapDataStream)
        {
            using var reader = new BinaryReader(mapDataStream, System.Text.Encoding.UTF8, leaveOpen: true);
            var typeCode = (GlobalMapDataTypeCode)reader.ReadByte();
            var chunkWidth = reader.ReadInt32();

            if (typeCode != expectedMapType)
            {
                // Log.Warning reads Unity's Time.frameCount, which is main-thread-only.
                Debug.LogWarning($"[WorldMapMemory] Map type mismatch. Expected {expectedMapType}, got {typeCode} for '{path}'.");
                return null;
            }

            var mapData = CreateMapDataForType(typeCode, chunkWidth, lastUpdated);
            mapData.Deserialize(mapDataStream);

            return mapData;
        }

        private static GlobalMapData CreateMapDataForType(
            GlobalMapDataTypeCode typeCode,
            int chunkWidth,
            DateTimeOffset? lastUpdated)
        {
            GlobalMapData mapData = typeCode switch
            {
                GlobalMapDataTypeCode.Terrain => new GlobalTerrainMapData(chunkWidth),
                GlobalMapDataTypeCode.Resource => new GlobalResourceMapData(chunkWidth),
                GlobalMapDataTypeCode.Empire => new GlobalEmpireMapData(chunkWidth),
                _ => throw new InvalidDataException($"Unknown GlobalMapDataTypeCode: {typeCode}")
            };

            mapData.LastUpdated = lastUpdated;
            return mapData;
        }
        private static Task SendWebRequestAsync(UnityWebRequest req)
        {
            var tcs = new TaskCompletionSource<bool>();
            var op = req.SendWebRequest();
            op.completed += _ =>
            {
                if (req.result is UnityWebRequest.Result.ConnectionError
                    or UnityWebRequest.Result.ProtocolError)
                    tcs.SetException(new Exception(req.error));
                else
                    tcs.SetResult(true);
            };
            return tcs.Task;
        }
    }
}