#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(BuffStatValidator), Name = "BuffStat Validator", 
    Description = "Supplies a warning if one of the stats provided by a Buff is equal to its default values, meaning " +
                  "that the values have more than likely not been set up.")]
public class BuffStatValidator : ValueValidator<Buff.BuffStat>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.Equals(default(Buff.BuffStat)))
        {
            result.AddWarning("This stat modifier on a buff has likely not been set up.");
        }
    }
}
#endif
