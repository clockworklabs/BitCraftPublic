using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using DevAccelerationSystem.Core;
using UnityEditor;
using UnityEditor.TextCore.Text;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;

namespace BitCraft.UI.Randy.Editor
{
    public class IconographySetupWindow : EditorWindow
    {
        private const int SamplingPointSize = 150;

        private const string AssetsFolder = "_Project/StaticAssets/Resources/Fonts/Icons";
        private const string AssetsRelativeDirectory = "Assets/" + AssetsFolder;
        private static string AssetsAbsoluteDirectory => $"{Application.dataPath}/{AssetsFolder}";

        private const string RegularFileName = "Icons SDF.asset";
        private const string RegularRelativePath = AssetsRelativeDirectory + "/" + RegularFileName;
        private static string RegularAbsolutePath => $"{AssetsAbsoluteDirectory}/{RegularFileName}";

        private const string BoldFileName = "Icons-Dilated SDF.asset";
        private const string BoldRelativePath = AssetsRelativeDirectory + "/" + BoldFileName;
        private static string BoldAbsolutePath => $"{AssetsAbsoluteDirectory}/{BoldFileName}";

        private const string BlackFileName = "Icons-Extra-Dilated SDF.asset";
        private const string BlackRelativePath = AssetsRelativeDirectory + "/" + BlackFileName;
        private static string BlackAbsolutePath => $"{AssetsAbsoluteDirectory}/{BlackFileName}";

        private const string EmpireFileName = "EmpireIcons SDF.asset";
        private const string EmpireRelativePath = AssetsRelativeDirectory + "/" + EmpireFileName;
        private static string EmpireAbsolutePath => $"{AssetsAbsoluteDirectory}/{EmpireFileName}";

        // private const string ScriptPath = "_Project/Scripts/UI/Icons.cs";
        // private const string ScriptRelativePath = "Assets/" + ScriptPath;
        // private static string ScriptAbsolutePath => $"{Application.dataPath}/{ScriptPath}";
        //
        // private FileSystemWatcher _scriptWatcher;
        // private FileSystemWatcher ScriptWatcher
        // {
        //     get => _scriptWatcher;
        //     set
        //     {
        //         if (_scriptWatcher == value) return;
        //         _scriptWatcher?.Dispose();
        //         _scriptWatcher = value;
        //         if (value != null)
        //         {
        //             value.NotifyFilter = NotifyFilters.Attributes
        //                                  | NotifyFilters.CreationTime
        //                                  | NotifyFilters.DirectoryName
        //                                  | NotifyFilters.LastAccess
        //                                  | NotifyFilters.LastWrite
        //                                  | NotifyFilters.Security
        //                                  | NotifyFilters.Size;
        //             value.Changed += OnChanged;
        //             value.EnableRaisingEvents = true;
        //         }
        //     }
        // }

        private FileSystemWatcher _assetsWatcher;
        private FileSystemWatcher AssetsWatcher
        {
            get => _assetsWatcher;
            set
            {
                if (_assetsWatcher == value) return;
                _assetsWatcher?.Dispose();
                _assetsWatcher = value;
                if (value != null)
                {
                    value.NotifyFilter = NotifyFilters.Attributes
                                         | NotifyFilters.CreationTime
                                         | NotifyFilters.DirectoryName
                                         | NotifyFilters.LastAccess
                                         | NotifyFilters.LastWrite
                                         | NotifyFilters.Security
                                         | NotifyFilters.Size;
                    value.Changed += OnChanged;
                    value.EnableRaisingEvents = true;
                }
            }
        }

        private FontAsset Regular { get; set; }
        private bool RegularDirty { get; set; }
        private bool RegularIsUpToDate { get; set; }
        private FontAsset Bold { get; set; }
        private bool BoldDirty { get; set; }
        private bool BoldIsUpToDate { get; set; }
        private FontAsset Black { get; set; }
        private bool BlackDirty { get; set; }
        private bool BlackIsUpToDate { get; set; }
        private FontAsset Empire { get; set; }
        private bool EmpireDirty { get; set; }
        private bool EmpireIsUpToDate { get; set; }

        private FaceInfo FaceInfo { get; set; }

        private List<int> CharacterTable { get; } = new();
        private string CharacterSequence { get; set; }

        private List<int> EmpireCharacterTable { get; } = new();
        private string EmpireCharacterSequence { get; set; }

        private void OnEnable()
        {
            Regular = AssetDatabase.LoadAssetAtPath<FontAsset>(RegularRelativePath);
            Bold = AssetDatabase.LoadAssetAtPath<FontAsset>(BoldRelativePath);
            Black = AssetDatabase.LoadAssetAtPath<FontAsset>(BlackRelativePath);
            Empire = AssetDatabase.LoadAssetAtPath<FontAsset>(EmpireRelativePath);

            var faceInfo = Regular.faceInfo;
            faceInfo.scale = 1;
            faceInfo.lineHeight = SamplingPointSize;
            faceInfo.ascentLine = SamplingPointSize;
            faceInfo.capLine = SamplingPointSize;
            faceInfo.meanLine = SamplingPointSize;
            faceInfo.baseline = 0;
            faceInfo.descentLine = 0.0001f;
            faceInfo.underlineOffset = 0;
            faceInfo.underlineThickness = 0;
            faceInfo.strikethroughOffset = SamplingPointSize * 0.4f;
            faceInfo.superscriptOffset = 0;
            faceInfo.superscriptSize = 0;
            faceInfo.subscriptOffset = 0;
            faceInfo.subscriptSize = 0;
            faceInfo.tabWidth = 0;

            FaceInfo = faceInfo;

            // ScriptWatcher = new FileSystemWatcher(ScriptAbsolutePath);
            AssetsWatcher = new FileSystemWatcher(AssetsAbsoluteDirectory, "*.asset");

            OnDirtyScript();
        }

        private void OnDisable()
        {
            // ScriptWatcher = null;
            AssetsWatcher = null;
        }

        private void OnGUI()
        {
            CheckRegular();
            CheckBold();
            CheckBlack();
            CheckEmpire();

            EditorGUILayout.LabelField("Regular Icons", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(RegularIsUpToDate ? "Font asset is up to date." : "Font asset is NOT up to date.", EditorStyles.label);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Update"))
            {
                FontAssetCreatorWindow.ShowFontAtlasCreatorWindow(Regular);
            }
            if (GUILayout.Button("Clear All Data"))
            {
                Regular.ClearFontAssetData(setAtlasSizeToZero: true);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("Dilated Icons", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(BoldIsUpToDate ? "Font asset is up to date." : "Font asset is NOT up to date.", EditorStyles.label);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Update"))
            {
                FontAssetCreatorWindow.ShowFontAtlasCreatorWindow(Bold);
            }
            if (GUILayout.Button("Clear All Data"))
            {
                Bold.ClearFontAssetData(setAtlasSizeToZero: true);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("Extra Dilated Icons", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(BlackIsUpToDate ? "Font asset is up to date." : "Font asset is NOT up to date.", EditorStyles.label);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Update"))
            {
                FontAssetCreatorWindow.ShowFontAtlasCreatorWindow(Black);
            }
            if (GUILayout.Button("Clear All Data"))
            {
                Black.ClearFontAssetData(setAtlasSizeToZero: true);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("Empire Icons", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(EmpireIsUpToDate ? "Font asset is up to date." : "Font asset is NOT up to date.", EditorStyles.label);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Update"))
            {
                FontAssetCreatorWindow.ShowFontAtlasCreatorWindow(Empire);
            }
            if (GUILayout.Button("Clear All Data"))
            {
                Empire.ClearFontAssetData(setAtlasSizeToZero: true);
            }
            EditorGUILayout.EndHorizontal();
        }

        [MenuItem("BitCraft/Setup Icons Font Assets")]
        private static void Generate()
        {
            var window = GetWindow<IconographySetupWindow>();
            window.titleContent = new GUIContent("Iconography Setup");
            window.Show();
        }

        private void OnChanged(object sender, FileSystemEventArgs e)
        {
            if (e.ChangeType != WatcherChangeTypes.Changed) return;

            var fullPath = e.FullPath.Replace('\\', '/');
            if (fullPath == RegularAbsolutePath)
            {
                RegularDirty = true;
                Repaint();
            }
            else if (fullPath == BoldAbsolutePath)
            {
                BoldDirty = true;
                Repaint();
            }
            else if (fullPath == BlackAbsolutePath)
            {
                BlackDirty = true;
                Repaint();
            }
            else if (fullPath == EmpireAbsolutePath)
            {
                EmpireDirty = true;
                Repaint();
            } // else if (fullPath == ScriptAbsolutePath)
            // {
            //     OnDirtyScript();
            // }
        }

        private void OnDirtyScript()
        {
            CharacterTable.Clear();
            EmpireCharacterTable.Clear();

            var groups = new List<Vector2Int>();
            var prevUnicode = -1;
            foreach (var unicode in GetIcons())
            {
                if (groups.Count <= 0 || prevUnicode < 0 || unicode > prevUnicode + 1)
                {
                    groups.Add(new Vector2Int(unicode, unicode));
                }
                else
                {
                    var groupIndex = groups.Count - 1;
                    var group = groups[groupIndex];
                    group.y = unicode;
                    groups[groupIndex] = group;
                }
                prevUnicode = unicode;
                CharacterTable.Add(unicode);
            }

            var sequenceBuilder = new StringBuilder();
            for (int i = 0, n = groups.Count; i < n; i++)
            {
                var group = groups[i];
                if (i > 0)
                {
                    sequenceBuilder.Append(",");
                }
                var firstChar = group.x;
                var lastChar = group.y;
                if (firstChar == lastChar)
                {
                    sequenceBuilder.Append($"{firstChar:x4}");
                }
                else
                {
                    sequenceBuilder.Append($"{firstChar:x4}-{lastChar:x4}");
                }
            }

            CharacterSequence = sequenceBuilder.ToString().ToUpperInvariant();

            groups.Clear();
            prevUnicode = -1;
            foreach (var unicode in GetEmpireIcons())
            {
                if (groups.Count <= 0 || prevUnicode < 0 || unicode > prevUnicode + 1)
                {
                    groups.Add(new Vector2Int(unicode, unicode));
                }
                else
                {
                    var groupIndex = groups.Count - 1;
                    var group = groups[groupIndex];
                    group.y = unicode;
                    groups[groupIndex] = group;
                }
                prevUnicode = unicode;
                EmpireCharacterTable.Add(unicode);
            }

            sequenceBuilder.Clear();
            for (int i = 0, n = groups.Count; i < n; i++)
            {
                var group = groups[i];
                if (i > 0)
                {
                    sequenceBuilder.Append(",");
                }
                var firstChar = group.x;
                var lastChar = group.y;
                if (firstChar == lastChar)
                {
                    sequenceBuilder.Append($"{firstChar:x4}");
                }
                else
                {
                    sequenceBuilder.Append($"{firstChar:x4}-{lastChar:x4}");
                }
            }

            EmpireCharacterSequence = sequenceBuilder.ToString().ToUpperInvariant();

            RegularDirty = true;
            BoldDirty = true;
            BlackDirty = true;
            EmpireDirty = true;
        }

        private void CheckRegular()
        {
            if (!RegularDirty) return;

            Regular.faceInfo = FaceInfo;
            var creationSettings = Regular.fontAssetCreationEditorSettings;
            var sequenceUpToDate = string.Equals(creationSettings.characterSequence, CharacterSequence, StringComparison.InvariantCultureIgnoreCase);
            if (!sequenceUpToDate)
            {
                creationSettings.pointSize = SamplingPointSize;
                creationSettings.characterSequence = CharacterSequence;
                Regular.fontAssetCreationEditorSettings = creationSettings;
            }

            Regular.SaveChanges(false);

            RegularIsUpToDate = sequenceUpToDate && Regular.characterTable.Count == CharacterTable.Count && CharacterTable.All(c => Regular.HasCharacter(c));

            RegularDirty = false;
        }
        private void CheckBold()
        {
            if (!BoldDirty) return;

            Bold.faceInfo = FaceInfo;
            var creationSettings = Bold.fontAssetCreationEditorSettings;
            var sequenceUpToDate = string.Equals(creationSettings.characterSequence, CharacterSequence, StringComparison.InvariantCultureIgnoreCase);
            if (!sequenceUpToDate)
            {
                creationSettings.pointSize = SamplingPointSize;
                creationSettings.characterSequence = CharacterSequence;
                Bold.fontAssetCreationEditorSettings = creationSettings;
            }

            Bold.SaveChanges(false);

            BoldIsUpToDate = sequenceUpToDate && Bold.characterTable.Count == CharacterTable.Count && CharacterTable.All(c => Bold.HasCharacter(c));

            BoldDirty = false;
        }
        private void CheckBlack()
        {
            if (!BlackDirty) return;

            Black.faceInfo = FaceInfo;
            var creationSettings = Black.fontAssetCreationEditorSettings;
            var sequenceUpToDate = string.Equals(creationSettings.characterSequence, CharacterSequence, StringComparison.InvariantCultureIgnoreCase);
            if (!sequenceUpToDate)
            {
                creationSettings.pointSize = SamplingPointSize;
                creationSettings.characterSequence = CharacterSequence;
                Black.fontAssetCreationEditorSettings = creationSettings;
            }

            Black.SaveChanges(false);

            BlackIsUpToDate = sequenceUpToDate && Black.characterTable.Count == CharacterTable.Count && CharacterTable.All(c => Black.HasCharacter(c));

            BlackDirty = false;
        }
        private void CheckEmpire()
        {
            if (!EmpireDirty) return;

            Empire.faceInfo = FaceInfo;
            var creationSettings = Empire.fontAssetCreationEditorSettings;
            var sequenceUpToDate = string.Equals(creationSettings.characterSequence, EmpireCharacterSequence, StringComparison.InvariantCultureIgnoreCase);
            if (!sequenceUpToDate)
            {
                creationSettings.pointSize = SamplingPointSize;
                creationSettings.characterSequence = EmpireCharacterSequence;
                Empire.fontAssetCreationEditorSettings = creationSettings;
            }

            EnsureAtlasTexturesAreReadable(Empire);
            Empire.SaveChanges(false);

            EmpireIsUpToDate = sequenceUpToDate && Empire.characterTable.Count == EmpireCharacterTable.Count && EmpireCharacterTable.All(c => Empire.HasCharacter(c));

            EmpireDirty = false;
        }

        private static void EnsureAtlasTexturesAreReadable(FontAsset fontAsset)
        {
            foreach (var atlasTexture in fontAsset.atlasTextures)
            {
                var serializedTexture = new SerializedObject(atlasTexture);
                var isReadable = serializedTexture.FindProperty("m_IsReadable");
                if (isReadable == null || isReadable.boolValue) continue;

                isReadable.boolValue = true;
                serializedTexture.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static List<int> GetIcons()
        {
            var basicIcons = GetIcons(typeof(BasicIcons));
            var simplifiedIcons = GetIcons(typeof(SimplifiedIcons));

            var list = new List<int>(basicIcons.Length + simplifiedIcons.Length);
            list.AddRange(basicIcons);
            list.AddRange(simplifiedIcons);

            var result = list.Distinct().ToList();
            result.Sort();

            return result;
        }
        private static List<int> GetEmpireIcons()
        {
            var basicIcons = GetIcons(typeof(EmpireIcons));

            var list = new List<int>(basicIcons.Length);
            list.AddRange(basicIcons);

            var result = list.Distinct().ToList();
            result.Sort();

            return result;
        }
        private static int[] GetIcons(Type iconsType) => iconsType.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(fi =>
            {
                if (!fi.IsLiteral || fi.IsInitOnly) return false;
                var value = fi.GetValue(null);
                if (value == null) return false;
                var stringValue = (string)value;
                return !string.IsNullOrWhiteSpace(stringValue);
            })
            .Select(f => (int)((string)f.GetValue(null))[0])
            .ToArray();
    }
}