#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;
using Sirenix.OdinValidator.Editor;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using System.Linq;
using BitCraft.StaticData;

[assembly:
    RegisterValidationRule(typeof(PortalConnectionGlobalValidator), Name = "PortalConnection Global Validator",
        Description =  "Ensures that no two PortalConnections have the same connections (entrances).")]

public class PortalConnectionGlobalValidator : GlobalValidator
{
    private const int ItemsToValidatePerFrame = 50;

    public override IEnumerable RunValidation(ValidationResult result)
    {
        int iteration = 0;
        var allConnections = StaticDataCache<PortalConnection>.Get().ToList();

        for (var i = 0; i < allConnections.Count; i++)
        {
            for (var j = i + 1; j < allConnections.Count; j++)
            {
                var ei = allConnections[i];
                var ej = allConnections[j];

                if (ei.entranceSpawnedPortal == ej.entranceSpawnedPortal &&
                    ei.entranceBuildingPortal == ej.entranceBuildingPortal)
                {
                    result.AddError("PortalConnection is defined twice.")
                        .WithMetaData("Connection1", ei)
                        .WithMetaData("Connection2", ej);
                }

                iteration++;
                if (iteration >= ItemsToValidatePerFrame)
                {
                    iteration = 0;
                    yield return null;
                }
            }
        }
    }
}
#endif