using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using BitCraft.Spacetime;
using BitCraft.GameSystems.AssetManagement;
using Newtonsoft.Json;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.UI;

namespace HexGridUtil
{
    public class InteriorToolSceneInputInitializer : MonoBehaviour
    {
        [SerializeField]
        private InteriorToolSceneManager manager;

        [SerializeField]
        private InteriorToolScenePreviewManager previewManager;

        private void Start()
        {
            InputHandler.Init();

            InputHandler.OnMouseClickOnGrid += this.manager.OnMouseClickOnGrid;
            InputHandler.OnMouseRightClickOnGrid += this.manager.OnMouseRightClickOnGrid;
            InputHandler.OnMouseRightClickOnMarker += this.manager.OnMouseRightClickOnMarker;

            InputHandler.OnKeyDown(KeyCode.Alpha1, this.manager.SetObjectSelectionMode);
            InputHandler.OnKeyDown(KeyCode.Keypad1, this.manager.SetObjectSelectionMode);

            InputHandler.OnKeyDown(KeyCode.Alpha2, this.manager.SetWalkableMode);
            InputHandler.OnKeyDown(KeyCode.Keypad2, this.manager.SetWalkableMode);

            InputHandler.OnKeyDown(KeyCode.Alpha5, this.manager.SetRotationModeLeft);
            InputHandler.OnKeyDown(KeyCode.Keypad5, this.manager.SetRotationModeLeft);

            InputHandler.OnKeyDown(KeyCode.Alpha6, this.manager.SetRotationModeRight);
            InputHandler.OnKeyDown(KeyCode.Keypad6, this.manager.SetRotationModeRight);

            InputHandler.OnKeyDown(KeyCode.Alpha4, this.manager.SetCenterMode);
            InputHandler.OnKeyDown(KeyCode.Keypad4, this.manager.SetCenterMode);

            InputHandler.OnMouseClickOnGrid += this.previewManager.OnMouseClickOnGrid;
            // InputHandler.OnMouseRightClickOnGrid += _ => this.previewManager.ClearAll();
            InputHandler.OnMouseMovementOnGrid += this.previewManager.OnMouseMovementOnGrid;
            InputHandler.OnKeyDown(KeyCode.Q, this.previewManager.RotateLeft);
            InputHandler.OnKeyDown(KeyCode.E, this.previewManager.RotateRight);
            InputHandler.OnKeyDown(KeyCode.Escape, this.manager.ResetSelectedTool);

            InputHandler.OnKeyDown(KeyCode.Space, manager.IncrementSelectionState);
        }

        private void OnDestroy()
        {
            InputHandler.ResetEvents();
        }
    }
}