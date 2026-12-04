using BitCraft;
using BitCraft.DeveloperTools;
using BitCraft.Spacetime;
using UnityEngine;
using System.Collections.Generic;

public class LightFootprintRenderer : IDeveloperTool
{
    public bool IsEnabled { get; set; }
    public KeyCode Hotkey => KeyCode.F4;
    public bool HotKeyModifierShift => true;
    bool IDeveloperTool.MustEnableInSettings => true;
    public string Name => "Light footprint renderer";

    private Dictionary<ulong, int> DbgObjects = new Dictionary<ulong, int>();



    void IDeveloperTool.OnToggle()
    {
        IsEnabled = !IsEnabled;
        if (IsEnabled)
        {
            OnEnable();
        }
        else
        {
            OnDisable();
        }
    }

    private void OnEnable()
    {
        SpacetimeService.conn.Db.LightSourceState.OnInsert += LightSourceState_OnInsert;
        SpacetimeService.conn.Db.LightSourceState.OnBeforeDelete += LightSourceState_OnBeforeDelete;

        foreach (var light in SpacetimeService.conn.Db.LightSourceState.Iter())
        {
            LightSourceState_OnInsert(null, light);
        }
    }

    private void OnDisable()
    {
        SpacetimeService.conn.Db.LightSourceState.OnInsert -= LightSourceState_OnInsert;
        SpacetimeService.conn.Db.LightSourceState.OnBeforeDelete -= LightSourceState_OnBeforeDelete;

        foreach (var obj in DbgObjects)
        {
            Dbg.HideObject(obj.Value);
        }
        DbgObjects.Clear();
    }

    private void LightSourceState_OnInsert(EventContext dbEvent, LightSourceState insertedValue)
    {
        var coord = LocationState.Get(insertedValue.EntityId).SmallHexTileCoordinates;
        var id = Dbg.DrawSmallGridOutline(coord, (uint)insertedValue.Radius, new Color(1, 1, 0, 0.2f), float.MaxValue);
        DbgObjects.Add(insertedValue.EntityId, id);
    }

    private void LightSourceState_OnBeforeDelete(EventContext dbEvent, LightSourceState deletedValue)
    {
        if (DbgObjects.Remove(deletedValue.EntityId, out int id))
        {
            Dbg.HideObject(id);
        }
    }

    public void DoUpdate() { }

    public void DoGUI() { }
}