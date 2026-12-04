using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Audio
{
    public class ModelImportDetector : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject gameObject)
        {
            AnimationSFX.NotifyOnModelImported(gameObject);
        }
    }
}