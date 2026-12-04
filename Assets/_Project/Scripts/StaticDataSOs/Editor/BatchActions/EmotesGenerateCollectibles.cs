#if ODIN_INSPECTOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using System.Linq;

namespace BitCraft.StaticData
{
    public class EmotesGenerateCollectibles : BatchAction
    {
        public bool AutoCollect;
        public bool StartingLoadout;
        public int MaxEquipCount;
        public Spacetime.Rarity Rarity = Spacetime.Rarity.Common;

        protected override string Description => "Generates Collectibles for Emotes";
        protected override void Execute()
        {
            var counter = 0;
            var collectibles = StaticDataCache<Collectible>.Get().Where(c => c.type == Spacetime.CollectibleType.Emote).Select(c => c.id).ToHashSet();


            foreach (var emote in StaticDataCache<Emote>.Get())
            {
                if (emote.enabledByCollectible != null && collectibles.Contains(emote.enabledByCollectible.id))
                {
                    continue; //Emote already has a collectible
                }

                Debug.Log($"Generating deed and collectible for emote '{emote.emoteName}'");

                var deed = ScriptableObject.CreateInstance<Item>();
                deed.compendiumEntry = false;
                deed.description = $"Deed for emote '{emote.emoteName}'";
                deed.itemName = $"Emote Deed: {emote.emoteName}";
                deed.rarity = Spacetime.Rarity.Common;
                deed.tier = 1;
                deed.editorDisplayName = "";
                deed.iconAssetName = "";
                deed.modelAssetName = "";
                deed.tag = "Emote Deed";

                var collectible = ScriptableObject.CreateInstance<Collectible>();
                collectible.autoCollect = AutoCollect;
                collectible.collectibleName = $"Emote {emote.emoteName}";
                collectible.deed = deed;
                collectible.description = "";
                collectible.locked = StartingLoadout;
                collectible.maxEquipCount = MaxEquipCount;
                collectible.rarity = Spacetime.Rarity.Common;
                collectible.startingLoadout = StartingLoadout;
                collectible.type = Spacetime.CollectibleType.Emote;
                collectible.tag = "Emote";
                collectible.displayString = "";
                collectible.iconAssetName = "";
                collectible.modelAssetName = "";
                collectible.variantMaterial = "";

                emote.enabledByCollectible = collectible;

                deed.SaveToFile();
                collectible.SaveToFile();
                EditorUtility.SetDirty(emote);

                counter++;
            }

            Debug.Log($"Generating deeds and collectibles for {counter} emotes.");
            AssetDatabase.SaveAssets();
        }
    }
}
#endif