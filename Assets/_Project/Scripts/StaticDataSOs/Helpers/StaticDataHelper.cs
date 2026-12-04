using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.Utilities.Editor;
#endif

namespace BitCraft.StaticData
{
    public static class StaticDataHelper
    {
#if UNITY_EDITOR
        public const string PlayerAnimatorControllerPath =
            "Assets/_Project/StaticAssets/Animations/Character/PlayerCharacterAnimatorController.controller";

        public const string StaticDataSOPath = "Assets/_Project/StaticData/ScriptableObjects";
        public const string StaticDataGlobalsPath = StaticDataSOPath + "/_Globals";

        private static Dictionary<Type, IList> _globalsCache = new();
#endif

#if UNITY_EDITOR
        public static T LoadGlobal<T>(string subPath = null) where T : Object
        {
            return LoadGlobals<T>(subPath)[0];
        }

        public static List<T> LoadGlobals<T>(string subPath = null) where T : Object
        {
            if (_globalsCache.TryGetValue(typeof(T), out var list))
            {
                return (List<T>)list;
            }

            var path = $"{StaticDataSOPath}/_Globals{(string.IsNullOrWhiteSpace(subPath) ? "" : $"/{subPath}")}";
            var loadedGlobals = AssetDatabaseExtensions.DeepFindAllAssetsOfType<T>(path)?.ToList() ?? new List<T>();
            _globalsCache.Add(typeof(T), loadedGlobals);
            return loadedGlobals;
        }

        public static void RefreshAllGlobals()
        {
            _globalsCache = new Dictionary<Type, IList>();
        }

        public static void RefreshGlobals<T>()
        {
            _globalsCache.Remove(typeof(T));
        }

        public static AnimatorController LoadPlayerAnimatorController()
        {
            var playerAnimator = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerAnimatorControllerPath);
            if (playerAnimator == null)
            {
                Debug.LogError($"The player's animator controller was not found at {PlayerAnimatorControllerPath}.");
                return null;
            }

            return playerAnimator;
        }
#endif

        /// <summary>
        /// For example, converts the string that's made up of the following 6 characters "\u0001" into the actual char it's supposed to represent. 
        /// </summary>
        public static char UnicodeStringToChar(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return default;
            }

            if (s.Length < 2)
            {
                Debug.LogError($"UnicodeStringToChar was passed a bad string: '{s}'");
                return default;
            }

            string intPart;
            if (s.StartsWith("u"))
            {
                intPart = s.Substring(1);
            }
            else if (s.StartsWith(@"\u"))
            {
                intPart = s.Substring(2);
            }
            else
            {
                Debug.LogError($"UnicodeStringToChar was passed a bad string: '{s}'");
                return default;
            }

            var codePoint = int.Parse(intPart, System.Globalization.NumberStyles.HexNumber);
            return (char)codePoint;
        }

        public static string CharToUnicode(char c)
        {
            return "\\u" + ((int)c).ToString("X4");
        }

        public static T IdStringToEntry<T>(string idString) where T : StaticDataScriptableObject
        {
            if (string.IsNullOrEmpty(idString))
            {
                return null;
            }

            var output = StaticDataCache<T>.Get().FirstOrDefault(entry => entry.id == int.Parse(idString));
            if (output == null)
            {
                Debug.LogError($"Couldn't find {typeof(T).Name} with ID {idString}");
            }

            return output;
        }

        public static IEnumerable<T> IdArrayStringToEntries<T>(string arrString) where T : StaticDataScriptableObject
        {
            if (string.IsNullOrEmpty(arrString))
            {
                return null;
            }

            arrString = arrString.Replace("\"", "");

            if (arrString.StartsWith('['))
            {
                arrString = arrString.Substring(1, arrString.Length - 2);
            }

            return arrString.Split(',').Select(IdStringToEntry<T>);
        }

        public static void RequestRunScene(string sceneAssetPath)
        {
#if UNITY_EDITOR
            var sceneName = Path.GetFileNameWithoutExtension(sceneAssetPath);

            var ok = EditorUtility.DisplayDialog("Edit Footprint",
                $"You're about to open and run the {sceneName} scene to edit this footprint. Continue?",
                "OK", "Cancel");

            if (!ok)
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (!SceneManager.GetSceneByName(sceneName).IsValid())
            {
                EditorSceneManager.OpenScene(sceneAssetPath, OpenSceneMode.Single);
            }

            EditorApplication.EnterPlaymode();
#endif
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        public static void OpenInspectorWindowNearCursor(Object asset, float windowPixelWidth = 500,
            float windowPixelHeight = 900)
        {
            GUIHelper.OpenInspectorWindow(asset);

            Vector2 mousePos = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
            Rect r = new Rect(mousePos.x, mousePos.y, windowPixelWidth, windowPixelHeight);

            var inspectorType = typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
            EditorWindow.GetWindow(inspectorType).position = r;
        }
#endif

        public static int GetToolMeshIndex(ToolType requiredTool, ToolMeshType meshType)
        {
#if UNITY_EDITOR
            if (requiredTool == null || meshType == null)
            {
                return -1;
            }
            
            var item = StaticDataCache<Tool>.Get()
                .FirstOrDefault(t => t.toolType == requiredTool && t.tier > 0 && t.tier < 6)?.item;
            if (item == null)
            {
                return -1;
            }
            
            return StaticDataCache<Equipment>.Get()
                .First(eq => eq.item == item).visibleMeshes.FindIndex(m => (m.editorAsset as EquipmentMeshAndMaterials)?.meshType.obj == meshType);
#else
            return -1;
#endif
        }

        public static int GetToolMeshIndexWithDefault(ToolType requiredTool, RecipePerformance perf)
        {
            var index = GetToolMeshIndex(requiredTool, perf?.toolMeshType.obj);
            return index == -1 ? 0 : index;
        }

        public static int GetToolMeshIndexWithDefault(List<ToolAndTier> toolReqs, RecipePerformance perf)
        {
            var firstTool = toolReqs is { Count: > 0 } ? toolReqs[0].Tool : null;
            return GetToolMeshIndexWithDefault(firstTool, perf);
        }

#if UNITY_EDITOR
        /// <summary>
        /// Clones the data of template into a target scriptable object, while retaining the target's name and ID.
        /// </summary>
        public static void CloneTemplate<T>(T template, T target) where T : StaticDataScriptableObject
        {
            var oldId = target.id;
            var oldName = target.name;

            var json = EditorJsonUtility.ToJson(template);
            EditorJsonUtility.FromJsonOverwrite(json, target);

            target.id = oldId;
            target.name = oldName;
        }
#endif
    }
}