using BitCraft.StaticData;
using UnityEngine;
using System.Linq;
using BitCraft.Spacetime;

#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor.Validation;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(BuildingWallFunctionValidator), Name = "Building Wall Function Validator",
    Description = "Checks that a building that has 'Wall' function has a corresponding entry in `Wall` table.")]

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