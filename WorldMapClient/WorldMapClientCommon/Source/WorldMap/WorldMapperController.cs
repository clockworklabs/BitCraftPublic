using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Config;
using WorldMapClientCommon.Source.WorldMap.Mappers;

namespace WorldMapClientCommon.Source.WorldMap;

public class WorldMapperController()
{
    private List<WorldMapper> TerrainMappers = [];
    private List<WorldMapper> ResourceMappers = [];
    private List<WorldMapper> EmpireMappers = [];
    private List<WorldMapper> SettlementMappers = [];
    private bool _initialized;
    
    public void Initialize()
    {
        Logger.Info($"World map controller has been initialized.");
        _initialized = true;
    }

    public void AddResourceMapper(ResourceMapper resourceMapper)
    {
        ResourceMappers.Add(resourceMapper);
    }

    public void AddTerrainMapper(TerrainMapper terrainMapper)
    {
        TerrainMappers.Add(terrainMapper);
    }

    public void AddEmpireMapper(EmpireMapper empireMapper)
    {
        EmpireMappers.Add(empireMapper);
    }

    private void AddSettlementMapper(SettlementMapper settlementMapper)
    {
        SettlementMappers.Add(settlementMapper);
    }

    public void Update()
    {
        if (!_initialized) return;
        
        // Logger.Info($"World map controller is updating...");
        UpdateMappers(TerrainMappers, AppSettings.Instance.TerrainMapperSettings.UpdateTimeSeconds);
        UpdateMappers(ResourceMappers, AppSettings.Instance.ResourceMapperSettings.UpdateTimeSeconds);
        UpdateMappers(EmpireMappers, AppSettings.Instance.EmpireMapperSettings.UpdateTimeSeconds);
        UpdateMappers(SettlementMappers, AppSettings.Instance.SettlementMapperSettings.UpdateTimeSeconds);
    }

    private void UpdateMappers(List<WorldMapper> mappers, float updateTimeSeconds)
    {
        foreach (var terrainMapper in mappers)
        {
            if (Math.Abs(terrainMapper.UpdateTimeSeconds - updateTimeSeconds) > .01f)
            {
                terrainMapper.SetUpdateTimeSeconds(updateTimeSeconds);
            }
        }
    }

    public void OnDirtySettings()
    {
        foreach (var empireMapper in EmpireMappers)
        {
            (empireMapper as EmpireMapper)?.OnDirtySettings();
        }
    }
}