using System;
using UnityEditor;
using UnityEngine;

namespace BitCraft.HexTerrainTools
{
    public class HexTerrainEntityCreatorWizard : ScriptableWizard
    {
        [SerializeField]
        private GameObject entityPrefab;

        private Action<GameObject> Callback { get; set; }

        public static void CreateWizard(Action<GameObject> callback)
        {
            var wizard = DisplayWizard<HexTerrainEntityCreatorWizard>("Create New Hex Terrain Entity", "Create");
            wizard.Callback = callback;
        }

        void OnWizardCreate()
        {
            Callback?.Invoke(entityPrefab);
        }

        void OnWizardUpdate()
        {
            if (entityPrefab != null && entityPrefab.scene.rootCount != 0)
            {
                entityPrefab = null;
            }

            if (entityPrefab == null)
            {
                errorString = "Please assign a prefab from the project";
                isValid = false;
            }
            else
            {
                isValid = true;
                errorString = null;
            }
        }
    }
}