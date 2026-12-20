using BitCraft.StaticData;
using UnityEngine;
using System.Linq;
using BitCraft.Spacetime;

#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor.Validation;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(BuildingWallFunctionValidator), Name = "Building Wall Function Validator",
    Description = "Checks that a building that has 'Wall' function has a corresponding entry in `Wall` table.")]

[assembly: RegisterValidationRule(typeof(BuildingInfrastructureValidator), Name = "Building Infrastructure Validator",
    Description = "Checks infrastructure radius and eligible placeable interactions.")]

public partial class BuildingInfrastructureValidator : ValueValidator<Building>
{
    protected override void Validate(ValidationResult result)
    {
        if (!Validate(Value, out string error)) result.AddError(error);
    }
}

public partial class BuildingWallFunctionValidator : ValueValidator<Building>
{
    protected override void Validate(ValidationResult result)
    {
        if (!Validate(Value, out string err))
        {
            result.AddError(err);
        }
    }
}
#endif

public partial class BuildingInfrastructureValidator
{
    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    public static bool Validate(Building building, out string error)
    {
        error = null;
        if (building == null) return true;
        bool infrastructure = building.functions?.Any(f => f.buildingType != null &&
            f.buildingType.category == BuildingCategory.Infrastructure) == true;
        var interactions = building.infrastructurePlaceableInteractions;
        if (!infrastructure)
        {
            if (building.infrastructureRadius != 0 || interactions?.Count > 0)
                error = "Infrastructure settings require an Infrastructure building function.";
        }
        else if (building.infrastructureRadius <= 0)
            error = "Infrastructure radius must be positive.";
        else if (interactions == null || interactions.Count == 0)
            error = "Infrastructure requires at least one affected placeable interaction.";
        else if (interactions.Any(x => x == null || x.placeable == null))
            error = "Infrastructure interactions must reference an existing placeable.";
        else if (interactions.GroupBy(x => x.placeable.id).Any(group => group.Count() > 1))
            error = "Select only one Infrastructure interaction per source placeable.";
        else if (!IsFinite(building.infrastructureMaxFuel) || building.infrastructureMaxFuel <= 0 ||
            !IsFinite(building.infrastructureFuelDrainPerHour) || building.infrastructureFuelDrainPerHour < 0)
            error = "Infrastructure requires a positive fuel capacity and a nonnegative hourly drain.";
        else if (building.infrastructureFuels == null || building.infrastructureFuels.Count == 0 ||
            building.infrastructureFuels.Any(f => f == null || f.item == null || !IsFinite(f.fuel) || f.fuel <= 0))
            error = "Infrastructure requires valid fuel items with positive fuel values.";
        else if (building.infrastructureFuels.GroupBy(f => f.item.id).Any(g => g.Count() > 1))
            error = "Infrastructure fuel inputs must be unique.";
        else if (building.infrastructureFuels.Any(f => f.outputs?.Any(o => o.type != ItemType.Item || o.item == null || o.quantity <= 0) == true))
            error = "Fuel outputs must be valid items with positive quantities.";
        return error == null;
    }
}

public partial class BuildingWallFunctionValidator
{
    public static bool Validate(Building val, out string error)
    {
        if (val == null)
        {
            error = null;
            return true;
        }

        if (val.functions.Where(a => a.buildingType.category == BuildingCategory.Wall).Any() &&
            !StaticDataCache<Wall>.Get().Any(w => w.building.id == val.id))
        {
            error = "Building has a 'Wall' function, but there's no corresponding entry in `Wall` table";
            return false;
        }

        error = null;
        return true;
    }
}