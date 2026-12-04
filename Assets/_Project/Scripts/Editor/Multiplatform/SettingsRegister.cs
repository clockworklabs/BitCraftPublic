using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace BitCraft.Multiplatform
{
    public static class SettingsRegister
    {
        private const string Providers = "Providers";

        private const string Lib = "Assets/_Project/Scripts/Lib/Multiplatform";
        private const string Editor = "Assets/_Project/Scripts/Editor/Multiplatform";

        private static string LibProvidersPath => $"{Lib}/{Providers}";
        private static string EditorProvidersPath => $"{Editor}/{Providers}";

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            var tabIndex = 0;
            var scrollPosition = Vector2.zero;
            var generator = new CodeGenerator(LibProvidersPath, EditorProvidersPath);

            string namespaceFilter = null;
            string classFilter = null;

            IEnumerable<Type> types = null;
            IEnumerable<Type> filteredTypes = null;

            var serializedObject = Settings.GetSerializedObject();

            var settings = serializedObject.targetObject as Settings;

            var provider = new SettingsProvider("Project/Multiplatform", SettingsScope.Project)
            {
                label = "Multiplatform",
                guiHandler = searchContext =>
                {
                    serializedObject.Update();

                    EditorGUILayout.LabelField("Platform Providers", EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    tabIndex = GUILayout.Toolbar(tabIndex, new[] { "Types", "Add New Providers" });
                    if (EditorGUI.EndChangeCheck())
                    {
                        scrollPosition = Vector2.zero;
                        if (tabIndex == 1)
                        {
                            scrollPosition = Vector2.zero;
                            namespaceFilter = null;
                            classFilter = null;

                            types = LoadTypes();
                            filteredTypes = null;
                        }
                    }

                    switch (tabIndex)
                    {
                        case 0:
                            {
                                string currentNamespace = null;
                                scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
                                if (settings.Types != null)
                                {
                                    foreach (var serializedType in settings.Types)
                                    {
                                        var type = serializedType.Type;
                                        if (type == null)
                                        {
                                            continue;
                                        }

                                        if (currentNamespace != type.Namespace)
                                        {
                                            currentNamespace = type.Namespace;
                                            EditorGUILayout.LabelField(currentNamespace, EditorStyles.boldLabel);
                                        }

                                        var toggle = EditorGUILayout.ToggleLeft(type.Name, true);
                                        if (!toggle)
                                        {
                                            settings.RemoveType(type);
                                            break;
                                        }
                                    }
                                }

                                EditorGUILayout.EndScrollView();

                                if (GUILayout.Button("Generate"))
                                {
                                    CreateFolders();

                                    if (settings.Types != null)
                                    {
                                        foreach (var sType in settings.Types)
                                        {
                                            var type = sType.Type;
                                            generator.Generate(type);
                                        }
                                    }

                                    AssetDatabase.Refresh();
                                }

                                break;
                            }
                        case 1:
                            {
                                EditorGUI.BeginChangeCheck();
                                namespaceFilter = EditorGUILayout.TextField("Namespace", namespaceFilter);
                                classFilter = EditorGUILayout.TextField("Class Name", classFilter);
                                if (EditorGUI.EndChangeCheck())
                                {
                                    filteredTypes = FilterTypes(types, classFilter, namespaceFilter);
                                }

                                if (filteredTypes != null)
                                {
                                    scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
                                    string currentNamespace = null;
                                    foreach (var type in filteredTypes)
                                    {
                                        if (currentNamespace != type.Namespace)
                                        {
                                            currentNamespace = type.Namespace;
                                            EditorGUILayout.LabelField(currentNamespace, EditorStyles.boldLabel);
                                        }

                                        EditorGUI.BeginChangeCheck();
                                        var toggle = EditorGUILayout.ToggleLeft(type.Name, settings.IsSet(type));
                                        if (EditorGUI.EndChangeCheck())
                                        {
                                            if (toggle)
                                            {
                                                settings.AddType(type);
                                            }
                                            else
                                            {
                                                settings.RemoveType(type);
                                            }
                                        }
                                    }

                                    EditorGUILayout.EndScrollView();
                                }

                                break;
                            }
                    }

                    serializedObject.ApplyModifiedProperties();

                    EditorUtility.SetDirty(settings);
                },

                keywords = new HashSet<string>(new[] { "Multiplatform", "Platform", "Providers" })
            };

            return provider;
        }

        private static void CreateFolders()
        {
            if (AssetDatabase.IsValidFolder(LibProvidersPath))
            {
                FileUtil.DeleteFileOrDirectory(LibProvidersPath);
            }
            if (AssetDatabase.IsValidFolder(EditorProvidersPath))
            {
                FileUtil.DeleteFileOrDirectory(EditorProvidersPath);
            }

            AssetDatabase.CreateFolder(Lib, Providers);
            AssetDatabase.CreateFolder(Editor, Providers);
        }

        private static IEnumerable<Type> LoadTypes()
        {
            var assemblies = CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies)
                                                .SelectMany(
                                                    assembly =>
                                                        new[] { assembly.outputPath }.Concat(assembly.allReferences))
                                                .Select(a => a.Replace('/', '\\').Split('\\').Last());

            return AppDomain.CurrentDomain.GetAssemblies()
                            .Where(assembly => assembly.IsDynamic ||
                                               assemblies.Contains(assembly.Location.Split('\\').Last()))
                            .SelectMany(assembly => assembly.GetTypes())
                            .Where(type => !type.IsGenericType && typeof(MonoBehaviour).IsAssignableFrom(type))
                            .OrderBy(type => type.Namespace).ThenBy(type => type.Name).ToArray();
        }

        private static IEnumerable<Type> FilterTypes(
            IEnumerable<Type> types,
            string classFilter,
            string namespaceFilter
        )
        {
            if (types == null || string.IsNullOrEmpty(classFilter) && string.IsNullOrEmpty(namespaceFilter))
            {
                return null;
            }

            return types.Where(type =>
            {
                var typeName = type.Name.ToLowerInvariant();
                var typeNamespace = string.IsNullOrEmpty(type.Namespace) ? "" : type.Namespace.ToLowerInvariant();
                namespaceFilter = string.IsNullOrEmpty(namespaceFilter) ? "" : namespaceFilter.ToLowerInvariant();

                if (!string.IsNullOrEmpty(classFilter))
                {
                    classFilter = string.IsNullOrEmpty(classFilter) ? "" : classFilter.ToLowerInvariant();

                    return typeName.StartsWith(classFilter) && typeNamespace.StartsWith(namespaceFilter);
                }

                return typeNamespace.StartsWith(namespaceFilter);
            });
        }
    }
}