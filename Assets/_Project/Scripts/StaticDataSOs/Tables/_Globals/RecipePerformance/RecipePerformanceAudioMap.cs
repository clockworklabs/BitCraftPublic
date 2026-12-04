using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Audio;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    [Serializable]
    public class RecipePerformanceAudioEntry : MappingEntry
    {
        [HideLabel]
        public AudioReference audio;

        public override bool IsMatch(string searchString)
        {
#if UNITY_EDITOR
            // ReSharper disable once SimplifyConditionalTernaryExpression
            return Key.Contains(searchString, StringComparison.InvariantCultureIgnoreCase) ||
                   audio.IsNull
                ? false
                : audio.Event.Path.Contains(searchString, StringComparison.InvariantCultureIgnoreCase);
#else
            return false;
#endif
        }

        public override bool HasNoValue()
        {
            return audio.IsNull;
        }

        public override bool HasCompleteValue()
        {
            return !audio.IsNull;
        }
    }

    public class RecipePerformanceAudioMap : MappingObject<RecipePerformanceAudioEntry>
    {
        [HideInInlineEditors]
        public RecipePerformance RecipePerformance;

        public AudioReference loopingAudio;

#if UNITY_EDITOR
        protected override List<string> Editor_GetKeys()
        {
            if (RecipePerformance == null || RecipePerformance.animationSet == null)
            {
                return null;
            }

            var startClip =
                RecipePerformance.Editor_FindClipFromStateName(RecipePerformance.animationSet.StartAnimation);
            var loopClip = RecipePerformance.Editor_FindClipFromStateName(RecipePerformance.animationSet.LoopAnimation);
            var endClip = RecipePerformance.Editor_FindClipFromStateName(RecipePerformance.animationSet.EndAnimation);

            var keys = new List<string>();

            if (startClip != null)
            {
                keys.AddRange(startClip.events.Where(e => e.functionName == "TriggerAudio")
                    .Select(e => e.stringParameter));
            }

            if (loopClip != null)
            {
                keys.AddRange(loopClip.events.Where(e => e.functionName == "TriggerAudio")
                    .Select(e => e.stringParameter));
            }

            if (endClip != null)
            {
                keys.AddRange(endClip.events.Where(e => e.functionName == "TriggerAudio")
                    .Select(e => e.stringParameter));
            }

            return keys.Distinct().ToList();
        }
#endif
    }
}