using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using UnityEngine.SceneManagement;

namespace BitCraft.SceneLoader
{
    public class SceneLoader : EditorWindow
    {
        public List<EditorSceneView> allProjectScenes;
        private Vector2 scrollPosition;
        private Vector2 favouritesScrollPosition;
        private int tab = 0;
        private string currentSearch;

        // Public Methods.
        [MenuItem("Window/Scene Loader")]
        public static void ShowWindow()
        {
            SceneLoader window = (SceneLoader)GetWindow(typeof(SceneLoader));
            window.titleContent.tooltip = "Scene Loader";
            window.titleContent.text = "Scene Loader";
        }

        private void InitScenes()
        {
            // Application path.
            string appPath = Application.dataPath.Replace('/', '\\');

            // All scenes.
            allProjectScenes = new List<EditorSceneView>();

            // Get file data for all scenes.
            FileInfo[] sceneInfo = (new DirectoryInfo(Application.dataPath)).GetFiles("*.unity", SearchOption.AllDirectories);
            for (int i = 0; i < sceneInfo.Length; i++)
            {
                EditorSceneView newScene = new EditorSceneView();
                newScene.sceneName = Path.GetFileNameWithoutExtension(sceneInfo[i].FullName);
                newScene.scenePath = sceneInfo[i].FullName;
                newScene.isFavourite = false;
                newScene.relativePath = newScene.scenePath.Replace(appPath, "Assets");
                allProjectScenes.Add(newScene);
            }

            LoadFavourites(allProjectScenes);
        }

        private void OnEnable()
        {
            InitScenes();
        }

        // Private Methods.
        void OnGUI()
        {
            // Header.
            OnDisplayHeader();
            DisplaySearchBar();

            tab = GUILayout.Toolbar(tab, new string[] { "Favourites", "All Scenes" });

            switch (tab)
            {
                case 0:
                    OnDisplayFavourites();
                    break;
                case 1:
                    OnDisplayAllScenes();
                    break;
            }
        }

        private void OnDisplayHeader()
        {
            GUIStyle headingStyle = new GUIStyle();
            headingStyle.fontSize = 16;
            headingStyle.fontStyle = FontStyle.Bold;

            Color headingColor = EditorGUIUtility.isProSkin ? Color.cyan : Color.blue;
            headingStyle.normal.textColor = headingColor;

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.Label("Scene Loader", headingStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        private void OnDisplayFavourites()
        {
            // Initial Favourites check count check.
            List<EditorSceneView> allFavourites = new List<EditorSceneView>();

            favouritesScrollPosition = GUILayout.BeginScrollView(favouritesScrollPosition, EditorStyles.helpBox, GUILayout.MaxHeight(500));

            for (int i = 0; i < allProjectScenes.Count; i++)
            {
                if (allProjectScenes[i].isFavourite)
                {
                    allFavourites.Add(allProjectScenes[i]);
                    DisplayScene(allProjectScenes[i], allProjectScenes[i].IsLoaded(), allProjectScenes[i].IsSceneInHierarchy());
                }
            }

            if (allFavourites.Count == 0)
            {
                GUI.color = Color.red;
                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
                GUILayout.Label("No Favourites to Display", EditorStyles.boldLabel);
                EditorGUILayout.EndHorizontal();
                GUILayout.EndScrollView();
                return;
            }

            GUILayout.EndScrollView();
            GUI.color = Color.white;
        }

        private void OnDisplayAllScenes()
        {
            GUI.color = Color.white;
            scrollPosition = GUILayout.BeginScrollView(scrollPosition, EditorStyles.helpBox, GUILayout.MaxHeight(500));

            for (int i = 0; i < allProjectScenes.Count; i++)
            {
                DisplayScene(allProjectScenes[i], allProjectScenes[i].IsLoaded(), allProjectScenes[i].IsSceneInHierarchy());
            }

            GUILayout.EndScrollView();
            GUI.color = Color.white;
        }

        private void DisplaySearchBar()
        {
            currentSearch = EditorGUILayout.TextField("Scene Search", currentSearch);
        }

        private void DisplayScene(EditorSceneView scene, bool isLoaded, bool isInHierarchy)
        {
            // Firstly check the scene search bar.
            if (currentSearch != null && currentSearch != "")
            {
                string sceneNameNoCaps = scene.sceneName.ToLower();
                string searchNoCaps = currentSearch.ToLower();
                if (!sceneNameNoCaps.Contains(searchNoCaps)) return;
            }

            GUI.backgroundColor = Color.white;
            string displayName = scene.sceneName;
            Scene currentScene = new Scene();

            if (isLoaded)
            {
                int sceneCount = SceneManager.sceneCount;

                for (int j = 0; j < sceneCount; j++)
                {
                    if (SceneManager.GetSceneAt(j).name == scene.sceneName)
                    {
                        currentScene = SceneManager.GetSceneAt(j);
                    }
                }

                if (currentScene.isDirty)
                {
                    GUI.backgroundColor = Color.yellow;
                    displayName += "   ***Contains Unsaved Changes***";
                }
                else
                {
                    GUI.backgroundColor = Color.green;
                }
            }

            // Load Button
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            if (!isLoaded)
            {
                if (GUILayout.Button("Load"))
                {
                    if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        scene.LoadScene(false);
                }
            }

            // Show name label.
            GUI.color = Color.white;
            GUILayout.Label(displayName);
            GUILayout.FlexibleSpace();

            bool prevSceneFavourite = scene.isFavourite;
            scene.isFavourite = GUILayout.Toggle(scene.isFavourite, "Favourite");
            if (prevSceneFavourite != scene.isFavourite)
            {
                ToggleSceneFavourite(scene);
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space();
        }

        private void ToggleSceneFavourite(EditorSceneView scene)
        {
            if (!EditorPrefs.HasKey("SceneFavourites"))
            {
                EditorPrefs.SetString("SceneFavourites", scene.sceneName + "*");
            }
            else
            {
                string currentSavedFavourites = EditorPrefs.GetString("SceneFavourites");
                if (currentSavedFavourites.Contains(scene.sceneName)) currentSavedFavourites = currentSavedFavourites.Replace(scene.sceneName + "*", "");
                else currentSavedFavourites += scene.sceneName + "*";

                EditorPrefs.SetString("SceneFavourites", currentSavedFavourites);
            }
        }

        private void LoadFavourites(List<EditorSceneView> sceneViews)
        {
            if (!EditorPrefs.HasKey("SceneFavourites")) return;

            string currentSavedFavourites = EditorPrefs.GetString("SceneFavourites");

            for (int i = 0; i < sceneViews.Count; i++)
            {
                if (currentSavedFavourites.Contains(sceneViews[i].sceneName))
                {
                    sceneViews[i].isFavourite = true;
                }
            }
        }

        public EditorSceneView GetSceneWithName(string sceneName)
        {
            for (int i = 0; i < allProjectScenes.Count; i++)
            {
                if (allProjectScenes[i].sceneName == sceneName) return allProjectScenes[i];
            }

            return null;
        }
    }

    public class EditorSceneView
    {
        public string sceneName;
        public string scenePath;
        public bool isFavourite;
        public string relativePath;

        public bool IsLoaded()
        {
            int sceneCount = SceneManager.sceneCount;

            for (int j = 0; j < sceneCount; j++)
            {
                if (SceneManager.GetSceneAt(j).name == sceneName) return SceneManager.GetSceneAt(j).isLoaded;
            }

            return false;
        }

        public bool IsSceneInHierarchy()
        {
            int sceneCount = SceneManager.sceneCount;

            for (int j = 0; j < sceneCount; j++)
            {
                if (SceneManager.GetSceneAt(j).name == sceneName) return true;
            }

            return false;
        }

        public void LoadScene(bool additive = true)
        {
            if (additive) EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            else EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        public void UnloadScene()
        {
            int sceneCount = SceneManager.sceneCount;

            for (int j = 0; j < sceneCount; j++)
            {
                if (SceneManager.GetSceneAt(j).name == sceneName) EditorSceneManager.CloseScene(SceneManager.GetSceneAt(j), false);
            }
        }

        public void RemoveScene()
        {
            int sceneCount = SceneManager.sceneCount;

            for (int j = 0; j < sceneCount; j++)
            {
                if (SceneManager.GetSceneAt(j).name == sceneName) EditorSceneManager.CloseScene(SceneManager.GetSceneAt(j), true);
            }
        }
    }
}