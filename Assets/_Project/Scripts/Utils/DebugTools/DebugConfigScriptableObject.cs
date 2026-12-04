using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class DebugConfigScriptableObject : ScriptableObject
{
    public static DebugConfigScriptableObject Instance { get; private set; }

    public Material ObjectMaterial;
    public Material SmallGridMaterial;
    public Material LargeGridMaterial;
    public Material ChunkBorderMaterial;
    public Material LineMaterial;

    void Awake()
    {
        Instance = this;
    }
}