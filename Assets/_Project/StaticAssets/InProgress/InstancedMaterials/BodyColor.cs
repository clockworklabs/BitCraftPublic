using lisandroct.Core.Utils;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BodyColor : MonoBehaviour
{
    List<Material> matArray;

    public Color selectedColor;

    public bool ApplyClamp;

    [SerializeField]
    [MinMax(0, 1)]
    private Vector2 _h = new Vector2(0, 1);
    public Vector2 H => _h;

    [SerializeField]
    [MinMax(0, 1)]
    private Vector2 _s = new Vector2(0, 1);
    public Vector2 S => _s;

    [SerializeField]
    [MinMax(0, 1)]
    private Vector2 _v = new Vector2(0, 1);
    public Vector2 V => _v;

    private void Start()
    {
        UpdateCharacterColor();
    }

    void CacheMaterialArray()
    {
        matArray = new List<Material>();
        Renderer[] r_Array = GetComponentsInChildren<Renderer>();
        foreach (Renderer r in r_Array)
        {
            foreach (Material m in r.materials)
            {
                if (m.name == "Base_Body (Instance)" || m.name.StartsWith("Mask_") || m.name.StartsWith("mask_"))
                {
                    matArray.Add(m);
                }
            }
        }
        //Debug.Log($"Material Count: {matArray.Count}");
    }

    Color ClampColor(Color unclampedColor)
    {
        //clamp color to selected HSV range
        Color.RGBToHSV(selectedColor, out float h, out float s, out float v);
        h = Mathf.Clamp(h, _h.x, _h.y);
        s = Mathf.Clamp(s, _s.x, _s.y);
        v = Mathf.Clamp(v, _v.x, _v.y);
        return Color.HSVToRGB(h, s, v);
    }

    public void SetBodyColor(Color color)
    {
        selectedColor = (ApplyClamp) ? ClampColor(color) : color;
    }

    public void UpdateCharacterColor()
    {
        CacheMaterialArray();
        Color appliedColor = selectedColor;
        if (ApplyClamp)
        {
            appliedColor = ClampColor(appliedColor);
        }
        foreach (Material m in matArray)
        {
            m.color = appliedColor;
        }
    }
}