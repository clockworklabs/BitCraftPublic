using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BitCraft.GameSystems.AssetManagement
{
    public class UIAssetManager
    {
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Font> Fonts = new Dictionary<string, Font>();

        public static void LoadAssets(Action done)
        {
            var spritesDone = false;
            var fontsDone = false;
            Addressables.LoadResourceLocationsAsync("ui element", typeof(Sprite)).Completed += handle =>
            {
                var list = handle.Result;
                var received = 0;
                var waitFor = list.Count;
                for (var i = 0; i < list.Count; i++)
                {
                    var location = list[i];
                    Addressables.LoadAssetAsync<Sprite>(location).Completed += handle =>
                    {
                        var sprite = handle.Result;
                        Sprites.Add(location.PrimaryKey, sprite);
                        received += 1;

                        if (received == waitFor && fontsDone)
                        {
                            done();
                        }
                    };
                }
            };
            Addressables.LoadResourceLocationsAsync("ui element", typeof(Font)).Completed += handle =>
            {
                var list = handle.Result;
                var received = 0;
                var waitFor = list.Count;
                for (var i = 0; i < list.Count; i++)
                {
                    var location = list[i];
                    Addressables.LoadAssetAsync<Font>(location).Completed += handle =>
                    {
                        var font = handle.Result;
                        Fonts.Add(location.PrimaryKey, font);
                        received += 1;

                        if (received == waitFor && spritesDone)
                        {
                            done();
                        }
                    };
                }
            };
        }

        public static Sprite GetSprite(string address)
        {
            if (string.IsNullOrEmpty(address))
            {
                return null;
            }

            return Sprites.TryGetValue(address, out var sprite) ? sprite : null;
        }

        public static Font GetFont(string address)
        {
            if (string.IsNullOrEmpty(address))
            {
                return null;
            }

            return Fonts.TryGetValue(address, out var font) ? font : null;
        }
    }
}