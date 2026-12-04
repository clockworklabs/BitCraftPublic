using BitCraft;
using BitCraft.DeveloperTools;
using UnityEngine;

public class CoordDisplay : IDeveloperTool
{
    private FloatHexTile? CurCoord;
    private GUIStyle style = new GUIStyle();

    public bool IsEnabled { get; set; }
    public KeyCode Hotkey => KeyCode.F4;
    public string Name => "Coord Display";
    bool IDeveloperTool.MustEnableInSettings => true;

    public CoordDisplay()
    {
        style.alignment = TextAnchor.UpperLeft;
        style.fontSize = Screen.height * 2 / 100;
        style.normal.textColor = new Color(1f, 0f, 0f, 1.0f);
    }

    void IDeveloperTool.OnToggle()
    {
        IsEnabled = !IsEnabled;
    }

    public void DoUpdate()
    {
        if (!IsEnabled)
        {
            return;
        }

        CurCoord = Dbg.FloatTileAtMousePosition();
        if (CurCoord.HasValue)
        {
            Dbg.DrawSmallGridOutline(CurCoord.Value.ParentSmallTile, 0, new Color(1, 0, 0, 0.5f), 0);
            Dbg.DrawLargeGridOutline(CurCoord.Value.ParentLargeTile, 0, new Color(0, 0, 1, 0.5f), 0);
        }
    }

    public void DoGUI()
    {
        if (!IsEnabled)
        {
            return;
        }

        int w = Screen.width, h = Screen.height;

        var rect = new Rect(0, 0, w, h * 2 / 100);

        if (!CurCoord.HasValue)
        {
            GUI.Label(rect, "N/A", style);
        }
        else
        {
            GUI.Label(rect, @$"{CurCoord.Value}
{CurCoord.Value.ParentSmallTile}
{CurCoord.Value.ParentLargeTile}
ChunkCoordinates: {CurCoord.Value.ChunkCoordinates}
Region: {CurCoord.Value.ChunkCoordinates.RegionIndex}", style);
        }
    }
}