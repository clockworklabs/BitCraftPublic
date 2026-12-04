#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using BitCraft.StaticData;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEditor;

namespace BitCraft.IconsTool
{
    public sealed class StaticDataSpriteEntry
    {
        public StaticDataScriptableObject Source { get; }
        public string AssetPath { get; }
        public int Id => Source.id;
        public string Name => Source.DisplayName;
        public string SpritePath { get; }
        public string Address => $"Sprites/{SpritePath}";

        public StaticDataSpriteEntry(StaticDataScriptableObject source, string spritePath)
        {
            Source = source;
            AssetPath = AssetDatabase.GetAssetPath(source);
            SpritePath = spritePath;
        }
    }

    public delegate void AfterLoadedAllSpritesDelegate(Dictionary<string, Dictionary<StaticDataSpriteEntry, bool?>> result);

    public class IconsToolGeneratorDataContainer
    {
        public event AfterLoadedAllSpritesDelegate AfterLoadedAllSprites;

        private readonly List<string> ignoredSpritePaths;
        private readonly List<GameObject> ignoredSceneObjects;
        private readonly Dictionary<string, Dictionary<StaticDataSpriteEntry, bool?>> results = new();
        private readonly HashSet<string> reportedTables = new();
        private bool waitForAllSpriteValidationsBeforeReport;
        private bool completed;
        public Action updateEditor;

        public IconsToolGeneratorDataContainer(List<GameObject> ignoredSceneObjects, List<string> ignoredSpritePaths)
        {
            this.ignoredSceneObjects = ignoredSceneObjects ?? new List<GameObject>();
            this.ignoredSpritePaths = ignoredSpritePaths ?? new List<string>();
        }

        public void Initialize(bool validateSprites, bool validateSpritesAreUsed, bool waitForAllSpriteValidationsBeforeReport)
        {
            this.waitForAllSpriteValidationsBeforeReport = waitForAllSpriteValidationsBeforeReport;
            // Register every entry before any load can complete synchronously.
            Register<Item>(x => x.iconAssetName);
            Register<Building>(x => x.iconAssetName);
            Register<Resource>(x => x.iconAssetName);
            Register<Collectible>(x => x.iconAssetName);
            // NPC icons are glyphs, not sprite addresses.
            if (!validateSprites)
                return;

            EditorApplication.update += AfterUpdateEditorApplication;
            foreach (var table in results)
            {
                foreach (var entry in table.Value.Keys.ToList())
                {
                    if (ignoredSpritePaths.Contains(entry.SpritePath))
                    {
                        AfterLoadedSprite(table.Key, entry, true);
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(entry.SpritePath))
                    {
                        AfterLoadedSprite(table.Key, entry, false);
                        continue;
                    }
                    var tableName = table.Key;
                    try
                    {
                        var handle = Addressables.LoadAssetAsync<Sprite>(entry.Address);
                        handle.Completed += operation =>
                        {
                            try
                            {
                                AfterLoadedSprite(tableName, entry, operation.Result != null);
                            }
                            finally
                            {
                                Addressables.Release(operation);
                            }
                        };
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception, entry.Source);
                        AfterLoadedSprite(tableName, entry, false);
                    }
                }
            }
            FinishIfComplete();
        }

        private void Register<T>(Func<T, string> iconPath) where T : StaticDataScriptableObject
        {
            StaticDataCache<T>.Refresh();
            results[typeof(T).Name] = StaticDataCache<T>.Get()
                .Select(asset => new StaticDataSpriteEntry(asset, iconPath(asset)))
                .ToDictionary(entry => entry, _ => (bool?)null);
        }

        private void AfterUpdateEditorApplication() => updateEditor?.Invoke();

        public List<Icon> ValidateSceneObjectsAreUsedInStaticData(Icon[] icons)
        {
            var unusedIcons = new List<Icon>();
            var spriteAddresses = new HashSet<string>(results.Values.SelectMany(table => table.Keys)
                .Where(entry => !string.IsNullOrWhiteSpace(entry.SpritePath)).Select(entry => entry.Address));
            foreach (var icon in icons)
            {
                if (IsIgnoredSceneObject(icon))
                    continue;
                var assetPath = Generator.ToAssetPath(icon).Replace('\\', '/');
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null)
                {
                    Debug.LogError($"Sprite '{Path.GetFileNameWithoutExtension(assetPath)}' is not rendered: {assetPath}", icon);
                    unusedIcons.Add(icon);
                    continue;
                }
                var address = AddressableEditorExtension.GetAddressableID(sprite);
                if (spriteAddresses.Contains(assetPath) || (!string.IsNullOrEmpty(address) && spriteAddresses.Contains(address)))
                    continue;
                Debug.LogError($"Sprite is not referenced by static data or has no Addressable address: {assetPath} ({address})", icon);
                unusedIcons.Add(icon);
            }
            return unusedIcons;
        }

        private bool IsIgnoredSceneObject(Icon icon)
        {
            if (ignoredSceneObjects.Contains(icon.gameObject))
                return true;
            for (var layer = icon.Layer; layer != null; layer = layer.Parent)
                if (ignoredSceneObjects.Contains(layer.gameObject))
                    return true;
            return false;
        }

        private void AfterLoadedSprite(string tableName, StaticDataSpriteEntry entry, bool success)
        {
            if (results[tableName][entry].HasValue)
                return;
            results[tableName][entry] = success;
            if (!success)
                Debug.LogError($"Static data sprite not found: {entry.AssetPath}, Id {entry.Id}, Name '{entry.Name}', SpritePath '{entry.SpritePath}'", entry.Source);
            if (!waitForAllSpriteValidationsBeforeReport && results[tableName].Values.All(value => value.HasValue))
                Report(tableName);
            FinishIfComplete();
        }

        private void Report(string tableName)
        {
            if (!reportedTables.Add(tableName))
                return;
            var table = results[tableName];
            var ignored = table.Keys.Count(entry => ignoredSpritePaths.Contains(entry.SpritePath));
            var failed = table.Values.Count(value => value == false);
            var message = $"Static data sprite validation: {tableName}: {table.Count - ignored - failed} valid, {failed} missing, {ignored} ignored ({table.Count} entries).";
            if (failed > 0)
                Debug.LogError(message);
            else
                Debug.Log(message);
        }

        private void FinishIfComplete()
        {
            if (completed || results.Values.Any(table => table.Values.Any(value => !value.HasValue)))
                return;
            completed = true;
            EditorApplication.update -= AfterUpdateEditorApplication;
            foreach (var tableName in results.Keys)
                Report(tableName);
            AfterLoadedAllSprites?.Invoke(results);
            updateEditor?.Invoke();
        }
    }
}
#endif