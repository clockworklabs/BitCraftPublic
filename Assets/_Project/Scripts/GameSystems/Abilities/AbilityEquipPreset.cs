using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityEquipPreset : AbilityBase
{
    public override string Title => $"Activate Equipment Preset {{0}}|~{PresetIndex}";

    private int PresetIndex { get; set; }

    protected override FloatHexTile Target => Player.Local.LocalFloatCoordinates;

    public AbilityEquipPreset(int presetIndex)
    {
        PresetIndex = presetIndex;
    }

    public override bool IsEnabled()
    {
        return SpacetimeService.conn.Db.EquipmentPresetState.Count >= PresetIndex;
    }

    public override bool Evaluate(out string errorMessage)
    {
        errorMessage = "";
        return IsEnabled();
    }

    protected override void Execute()
    {
        SpacetimeService.conn.Reducers.EquipmentPresetActivate(PresetIndex);
    }
}