using BitCraft.Spacetime;
using System.Collections.Generic;

public interface IProject
{
    int ActionsRequired { get; }
    float TimeRequirement { get; }
    string AnimationStart { get; }
    List<InputItemStack> ConsumedCargoStacks { get; }
    List<InputItemStack> ConsumedItemStacks { get; }
    List<ToolRequirement> ToolRequirements { get; }
    int ToolMeshIndex { get; }
    string Name { get; }
    int OutputId { get; }
    List<FootprintTile> Footprints { get; }
    int SkillId { get; }
    void GetRishValues(out string description, out string iconAssetName, out string structureName, out int tierNumber);

    public SkillType? GetSkillType()
    {
        var skillId = SkillId;
        if (skillId > (int)SkillType.Any)
        {
            return (SkillType)skillId;
        }
        return null;
    }
}