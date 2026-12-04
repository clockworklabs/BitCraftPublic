using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    /// <summary>
    /// Main menu panel: lists scenes from registry; on pick calls ExitScene then EnterSceneAsync.
    /// This component is the panel (inherits T_Panel); show/hide via SetVisible when scene changes.
    /// </summary>
    public class T_WorldControllerMainMenu : T_Panel
    {
        [Header("Menu")]
        public Button WorldControllerButton;
        public Button WorldMapExporterButton;

        private void Start()
        {
            T_WorldControllerConnection.OnSceneChanged += OnSceneChanged;
            OnSceneChanged(T_WorldControllerConnection.CurrentScene);

            if (WorldControllerButton != null)
                WorldControllerButton.onClick.AddListener(() => PickScene(T_WorldControllerScene.WorldController));
            if (WorldMapExporterButton != null)
                WorldMapExporterButton.onClick.AddListener(() => PickScene(T_WorldControllerScene.WorldMapExporter));
        }

        private void OnDestroy()
        {
            T_WorldControllerConnection.OnSceneChanged -= OnSceneChanged;
        }

        private void OnSceneChanged(T_WorldControllerScene scene)
        {
            SetVisible(scene == null);
        }

        private void PickScene(T_WorldControllerScene scene)
        {
            StartCoroutine(EnterSceneRoutine(scene));
        }

        private IEnumerator EnterSceneRoutine(T_WorldControllerScene scene)
        {
            T_WorldControllerConnection.ExitScene();

            var task = T_WorldControllerConnection.EnterSceneAsync(scene);
            while (!task.IsCompleted)
                yield return null;

            if (task.IsFaulted)
                Debug.LogError($"[WorldControllerMainMenu] EnterScene failed: {task.Exception?.GetBaseException()?.Message}");
        }
    }
}
