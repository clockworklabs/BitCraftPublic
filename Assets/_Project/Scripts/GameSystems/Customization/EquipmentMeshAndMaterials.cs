using System.Collections.Generic;
using BitCraft.StaticData;
using UnityEngine;

public class EquipmentMeshAndMaterials : ScriptableObject
{
    public GlobalPicker<ToolMeshType> meshType;
    public Mesh mesh;
    public List<Material> materials;
}