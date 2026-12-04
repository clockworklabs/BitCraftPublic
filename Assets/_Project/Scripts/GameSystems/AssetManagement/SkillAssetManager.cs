using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.GameSystems.AssetManagement
{
    public class SkillAssetManager
    {
        public static Dictionary<int, Sprite> SpriteIndex = new Dictionary<int, Sprite>();

        public static Sprite DefaultSprite;

        public static void LoadAssets(Action done)
        {
            var totalCount = SpacetimeService.conn.Db.SkillDesc.Iter().Count();
            var currentCount = 0;
            foreach (var skill in SkillDesc.Enumerator)
            {
                var spriteName = skill.IconAssetName;
                AddressableAssetsManager.LoadSprite(spriteName, sprite =>
                {
                    ++currentCount;
                    if (sprite != null)
                    {
                        SpriteIndex[skill.Id] = sprite;
                    }
                    if (currentCount == totalCount)
                    {
                        done();
                    }
                });
            }
        }

        public static Sprite GetIcon(int id)
        {
            Sprite sprite;
            SpriteIndex.TryGetValue(id, out sprite);
            if (sprite != null)
            {
                return sprite;
            }

            return DefaultSprite;
        }
    }
}