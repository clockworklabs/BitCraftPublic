using BitCraft.WorldGeneration_4_0;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public class WorldRegionDefinition : ScriptableObject
{
    [Range(1, 15)]
    public int Size = 1;
    public int SizeSqr => Size * Size;

    [Range(1, 4)]
    public int MobMonitorsPerRegionSqrt = 1;

    public WorldDefinition[] RegionMaps = new WorldDefinition[1];

    public bool ValidateMapSize()
    {
        //Allow null maps (for now)
        Vector2Int? size = null;
        foreach (var map in RegionMaps)
        {
            if (size == null)
            {
                size = map?.Size;
            }
            else if (map != null && map.Size != size)
            {
                return false;
            }
        }
        return true;
    }
}

[CustomEditor(typeof(WorldRegionDefinition))]
public class WorldRegionDefinitionEditor : Editor
{
    const int MARGIN = 4;

    GUIStyle RegionInfoStyle;

    private WorldPreview[] Previews;
    private WorldRegionDefinition Def => target as WorldRegionDefinition;

    private void OnEnable()
    {
        InitPreviews(Def.SizeSqr);
    }

    private void InitPreviews(int regionCount)
    {
        int size = Def.Size;
        Previews = new WorldPreview[regionCount];
        for (int i = 0; i < regionCount; i++)
        {
            var val = Def.RegionMaps[i];
            if (val != null)
            {
                Previews[i] = new WorldPreview(val, 256);
            }
        }
    }

    public override void OnInspectorGUI()
    {
        if (RegionInfoStyle == null)
        {
            RegionInfoStyle = new GUIStyle(GUI.skin.label);
            RegionInfoStyle.alignment = TextAnchor.UpperCenter;
        }

        int oldSize = Def.Size;
        int size = EditorGUILayout.IntSlider("Size", oldSize, 1, 15);
        int regionCount = size * size;
        EditorGUILayout.LabelField($"Region count: {regionCount}");
        if (oldSize != size)
        {
            Def.Size = size;
            Def.RegionMaps = new WorldDefinition[regionCount];
            EditorUtility.SetDirty(target);
            InitPreviews(regionCount);
        }

        GUILayout.Space(10);
        var oldMobCount = Def.MobMonitorsPerRegionSqrt;
        var newMobCount = EditorGUILayout.IntSlider("Mob monitors per region (sqrt)", oldMobCount, 1, 4);
        if (oldMobCount != newMobCount)
        {
            Def.MobMonitorsPerRegionSqrt = newMobCount;
            EditorUtility.SetDirty(target);
        }
        EditorGUILayout.LabelField("Total mob monitors (including interiors): " + regionCount * (newMobCount * newMobCount + 1));

        GUILayout.Space(10);
        int screenSize = (Screen.width - 24) / size;
        for (int y = size - 1; y >= 0; y--)
        {
            EditorGUILayout.BeginHorizontal();
            for (int x = 0; x < size; x++)
            {
                RegionObject(x, y, size, screenSize);
                GUILayout.Space(MARGIN);
            }
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(MARGIN);
        }

        GUILayout.Space(10);
        if (!Def.ValidateMapSize())
        {
            GUI.color = Color.red;
            EditorGUILayout.LabelField("All maps must be the same size");
            GUI.color = Color.white;
        }
    }

    private void RegionObject(int x, int y, int worldSize, int screenSize)
    {
        int i = x + y * worldSize;
        var rect = GUILayoutUtility.GetRect(screenSize - MARGIN, screenSize - MARGIN);

        var oldVal = Def.RegionMaps[i];
        var newVal = EditorGUI.ObjectField(rect, oldVal, typeof(WorldDefinition), false);
        rect.width -= 20;
        if (oldVal != newVal)
        {
            Def.RegionMaps[i] = newVal as WorldDefinition;
            EditorUtility.SetDirty(target);
            if (newVal == null)
                Previews[i] = null;
            else
                Previews[i] = new WorldPreview(newVal as WorldDefinition, 32);
        }
        if (Previews[i] != null)
        {
            EditorGUI.DrawTextureTransparent(rect, Previews[i].Texture);
        }
        EditorGUI.LabelField(rect, $"Region {i + 1}", RegionInfoStyle);
        if (newVal != null)
        {
            EditorGUI.LabelField(rect, $"\n{newVal.name}", RegionInfoStyle);
        }
    }
}