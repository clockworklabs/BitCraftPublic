using System;
using UnityEditor;
using UnityEngine;

public class DefaultMaterialMode : AssetPostprocessor
{
    // This method is called automatically when an asset is imported
    void OnPostprocessModel(GameObject model)
    {
        // Check if the imported asset is an FBX file
        if (assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
        {
            ModelImporter importer = assetImporter as ModelImporter;

            if (importer != null)
            {
                // Set the Material Creation Mode to None
                importer.materialImportMode = ModelImporterMaterialImportMode.None;

            }
        }
    }
}