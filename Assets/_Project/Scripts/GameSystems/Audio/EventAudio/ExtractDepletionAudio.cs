using BitCraft.Spacetime;
using System;

namespace BitCraft.Audio
{
    public class ExtractDepletionAudio
    {
        public static event Action<ExtractionRecipeDesc, ExtractDepletionEntry> OnDepleteAudio;

        private ExtractDepletionAudioMap map;

        public ExtractDepletionAudio(ExtractDepletionAudioMap map)
        {
            this.map = map;

            ExtractHandler.OnExtractDepletion += OnDepletion;
        }

        private void OnDepletion(ExtractionRecipeDesc recipe, SmallHexTile smallTile)
        {
            if (!map)
                return;

            var worldPos = TerrainChunks.Position(smallTile);

            if (map.GetEntry(recipe.Id.ToString(), out var audioEntry))
                Audio.PlayOneShot(audioEntry.DepletionAudio, worldPos);

            OnDepleteAudio?.Invoke(recipe, audioEntry);
        }
    }
}