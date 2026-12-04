#if !BITCRAFT_PRODUCTION
#define ENABLE_BLUEPRINTS
#endif

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;
using BitCraft;

public class BlueprintManager
{
    private const string GLOBAL_ENV_VAR = "BITCRAFT_BLUEPRINT_PATH";
    private const string FOLDER_NAME = "Blueprints";
    private const string EXTENSION = ".json";
    private const string EXTENSION_FILTER = "*" + EXTENSION;

    public static readonly string LocalPath = Path.GetFullPath(Path.Combine(Application.persistentDataPath, FOLDER_NAME));
    public static readonly string GlobalPath = Path.GetFullPath(Path.Combine(Application.dataPath, "_Project", "Tools", FOLDER_NAME));
    public static readonly bool IsGlobalPathAvailable;



    static BlueprintManager()
    {
#if ENABLE_BLUEPRINTS
        //Ensure folder exists
        DirectoryInfo di = new DirectoryInfo(LocalPath);
        di.Create();

        var env = Environment.GetEnvironmentVariable(GLOBAL_ENV_VAR);
        if (!string.IsNullOrEmpty(env))
        {
            try
            {
                //Ensure folder exists
                DirectoryInfo di2 = new DirectoryInfo(env);
                di2.Create();
                GlobalPath = env;
                IsGlobalPathAvailable = true;
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to get global blueprint path from environment variable: {e.Message}");
                IsGlobalPathAvailable = false;
            }
        }

#if UNITY_EDITOR
        IsGlobalPathAvailable = true;
        if (env != GlobalPath)
        {
            //This allows us to use global folder in builds as long as the game was launched in editor at some point
            Environment.SetEnvironmentVariable(GLOBAL_ENV_VAR, GlobalPath, EnvironmentVariableTarget.User);
        }
#endif
#endif //ENABLE_BLUEPRINTS
    }

    public static void Save(string filename, Blueprint blueprint, bool isGlobal, bool overwrite = false)
    {
#if ENABLE_BLUEPRINTS
        if (blueprint == null)
        {
            throw new Exception("Blueprint expected");
        }

        string fn = GetFullFilename(filename, isGlobal);
        if (File.Exists(fn))
        {
#if UNITY_EDITOR
            if (!overwrite && !UnityEditor.EditorUtility.DisplayDialog("Overwrite File?", $"Blueprint {filename} already exists. Would you like to overwrite it?", "Yes", "No"))
            {
                return;
            }
#else
            if (!overwrite)
            {
                throw new Exception($"Blueprint {filename} already exists and overwrite is set to false");
            }
#endif
        }

        var json = Newtonsoft.Json.JsonConvert.SerializeObject(blueprint);
        File.WriteAllText(fn, json);
#endif //ENABLE_BLUEPRINTS
    }

    public static bool DoesBlueprintExist(string filename, bool isGlobal)
    {
#if ENABLE_BLUEPRINTS
        string fn = GetFullFilename(filename, isGlobal);
        return File.Exists(fn);
#else
        return false;
#endif
    }

    public static string[] ListAll(bool isGlobal)
    {
#if ENABLE_BLUEPRINTS
        if (isGlobal && !IsGlobalPathAvailable)
        {
            throw new Exception("Global blueprints not available");
        }

        return Directory.GetFiles(isGlobal ? GlobalPath : LocalPath, EXTENSION_FILTER);
#else
        return new string[0];
#endif
    }

    public static string LoadAsString(string filename, bool isGlobal)
    {
#if ENABLE_BLUEPRINTS
        string fn = GetFullFilename(filename, isGlobal);
        if (!File.Exists(fn))
        {
            Debug.LogError("Blueprint not found: " + filename);
            return null;
        }

        try
        {
            string json = File.ReadAllText(fn);
            return json;
        }
        catch
        {
            Debug.LogError("Failed to load blueprint " + filename);
            throw;
        }
#else
        return null;
#endif
    }

    public static Blueprint Load(string filename, bool isGlobal)
    {
#if ENABLE_BLUEPRINTS
        string json = LoadAsString(filename, isGlobal);
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            var r = Newtonsoft.Json.JsonConvert.DeserializeObject<Blueprint>(json);
            return r;
        }
        catch
        {
            Debug.LogError("Failed to deserialize blueprint " + filename);
            throw;
        }
#else
        return null;
#endif
    }

    private static string GetFullFilename(string filename, bool isGlobal)
    {
#if ENABLE_BLUEPRINTS
        if (isGlobal && !IsGlobalPathAvailable)
        {
            throw new Exception("Global blueprints not available");
        }

        if (!Path.HasExtension(filename))
        {
            filename += EXTENSION;
        }
        string fn = Path.Combine(isGlobal ? GlobalPath : LocalPath, filename);
        return fn;
#else
        return filename;
#endif
    }



    [Serializable]
    public class Blueprint
    {
        [Newtonsoft.Json.JsonProperty]
        private int FormatVersion = 1;

        public OffsetCoordinatesNoDimension OriginalPosition; //Large tile
        public BlueprintSettings Settings;
        //public List<OffsetCoordinatesNoDimension> AreaLargeTiles;
        public List<OffsetCoordinatesNoDimension> AreaSmallTiles;
        public List<TerrainInfo> Terrain;
        public List<BlueprintBuilding> Buildings;
        public List<BlueprintResource> Resources;
        public List<BlueprintPaving> Pavement;

        //For preview
        public List<OffsetCoordinatesNoDimension> PreviewSmallTiles;
        public List<OffsetCoordinatesNoDimension> PreviewLargeTiles;

        [Serializable]
        public struct OffsetCoordinatesNoDimension
        {
            public int X, Z;

            public static implicit operator OffsetCoordinatesNoDimension(OffsetCoordinates coord)
            {
                return new OffsetCoordinatesNoDimension() { X = coord.X, Z = coord.Z };
            }
        }

        [Serializable]
        public struct TerrainInfo
        {
            public OffsetCoordinatesNoDimension Coordinates;
            public short Elevation;
            public short WaterLevel;
        }

        [Serializable]
        public struct BlueprintBuilding
        {
            public OffsetCoordinatesNoDimension Coordinates;
            public int BuildingDescId;
            public int Direction;
        }

        [Serializable]
        public struct BlueprintResource
        {
            public OffsetCoordinatesNoDimension Coordinates;
            public int ResourceDescId;
            public int Direction;
        }

        [Serializable]
        public struct BlueprintPaving
        {
            public OffsetCoordinatesNoDimension Coordinates;
            public int PavingDescId;
        }
    }

    [Serializable]
    public struct BlueprintSettings
    {
        public bool IncludeTerrain;
        public bool IncludeBuildings;
        public bool IncludeResources;
        public bool IncludePavement;

        [Newtonsoft.Json.JsonIgnore]
        public bool HasLargeGrid => IncludeTerrain;
        [Newtonsoft.Json.JsonIgnore]
        public bool HasSmallGrid => IncludeBuildings | IncludeResources | IncludePavement;

        public static BlueprintSettings Default => new BlueprintSettings
        {
            IncludeTerrain = true,
            IncludeBuildings = true,
            IncludeResources = true,
            IncludePavement = true,
        };
    }
}