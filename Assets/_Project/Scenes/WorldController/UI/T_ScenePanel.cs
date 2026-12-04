using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    /// <summary>
    /// Panel that shows only for a specific scene. Subscribes to OnSceneChanged; camera and tools stay, only this UI switches.
    /// Set SceneId to None to show when no scene is active (e.g. main menu).
    /// </summary>
    public class T_ScenePanel : T_Panel
    {
        [Tooltip("Which scene shows this panel. None = show when disconnected (e.g. main menu).")]
        public T_WorldControllerSceneId SceneId = T_WorldControllerSceneId.None;

        [Header("Navigation")]
        [Tooltip("Optional. Wire in inspector to return to main menu.")]
        public Button BackToMainMenuButton;

        public virtual void OnEnable()
        {
            T_WorldControllerConnection.OnSceneChanged += OnSceneChanged;
            OnSceneChanged(T_WorldControllerConnection.CurrentScene);
            if (BackToMainMenuButton != null)
                BackToMainMenuButton.onClick.AddListener(OnBackToMainMenuClicked);
        }

        public virtual void OnDisable()
        {
            if (BackToMainMenuButton != null)
                BackToMainMenuButton.onClick.RemoveListener(OnBackToMainMenuClicked);
            T_WorldControllerConnection.OnSceneChanged -= OnSceneChanged;
        }

        private void OnBackToMainMenuClicked()
        {
            T_WorldControllerConnection.ExitScene();
        }

        private void OnSceneChanged(T_WorldControllerScene scene)
        {
            bool show = SceneId == T_WorldControllerSceneId.None
                ? scene == null
                : scene != null && scene.Id == SceneId;
            SetVisible(show);
        }
    }
}
