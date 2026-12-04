using BitCraft;
using BitCraft.DeveloperTools;
using BitCraft.Spacetime;
using UnityEngine;

public class WindDisplay : IDeveloperTool
{
    public bool IsEnabled { get; set; }
    public bool MustEnableInSettings => true;
    public bool HotKeyModifierShift => true;
    public KeyCode Hotkey => KeyCode.F11;
    public string Name => "Wind Display";

    private int Scale = 4096 * 8;
    private const int RANGE = 20;

    void IDeveloperTool.OnToggle()
    {
        IsEnabled = !IsEnabled;
    }

    public void DoUpdate()
    {
        if (!IsEnabled || Player.Local == null)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.KeypadMinus))
        {
            Scale *= 2;
        }
        if (Input.GetKeyDown(KeyCode.KeypadPlus) && Scale > 1)
        {
            Scale /= 2;
        }

        Vector2 rotate(Vector2 v, float delta)
        {
            return new Vector2(
                v.x * Mathf.Cos(delta) - v.y * Mathf.Sin(delta),
                v.x * Mathf.Sin(delta) + v.y * Mathf.Cos(delta)
            );
        }

        var oldDbg = Dbg.IsMomentary;
        Dbg.IsMomentary = true;

        var coord = Player.Local.FloatCoordinates;
        var oc = coord.Coordinates.ToOffsetCoordinates();
        for (int x = oc.X - RANGE * Scale; x <= oc.X + RANGE * Scale; x += Scale)
        {
            for (int z = oc.Z - RANGE * Scale; z <= oc.Z + RANGE * Scale; z += Scale)
            {
                var oc2 = new OffsetCoordinates(x, z, 1);
                var fc = new FloatHexTile(oc2);
                var v1 = fc.ToCenterPositionVector2();
                var noise = WindSystem.Sample(fc);
                var v2 = v1 + rotate(new Vector2(Scale / 350, 0), noise);
                Dbg.DrawLine(v1.xyz(50), v2.xyz(50), Color.white, 0f);
            }
        }

        {
            var elevation = TerrainChunks.GetElevation(coord.ParentLargeTile) + 8;
            var v1 = Player.Local.transform.position.xz();
            var noise = WindSystem.Sample(coord);
            var v2 = v1 + rotate(new Vector2(3, 0), noise);
            Dbg.DrawLine(v1.xyz(elevation), v2.xyz(elevation), Color.white, 0f);
        }

        Dbg.IsMomentary = oldDbg;
    }

    public void DoGUI()
    {
        var textSize = Mathf.RoundToInt(Screen.height * 0.85f / 35);
        GUI.Label(new Rect(10, 10, Screen.width, textSize), "Wind overlay\r\nNumPad+ to increase resolution\r\nNumPad- to decrease resolution", new GUIStyle
        {
            fontSize = textSize,
            normal = { textColor = Color.red }
        });
    }
}