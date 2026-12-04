using System;
using BitCraft.UI.Randy;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public class ShowStoryIntro : AtomicAction
    {
        public override string Description => "Shows the story intro and waits for it and the wake up cinematic to finish.";

        public override void Execute() => StoryIntro.Show();

        public override void Tick()
        {
#if UNITY_EDITOR
            // Keeps the stage repeatable while iterating on the intro.
            if (UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.FORCE_INTRO_CINEMATIC, false)) return;
#endif
            if (!StoryIntro.Showing && !StoryIntro.Fading && IntroCinematicController.Instance == null)
            {
                Done();
            }
        }

        public override void SkipState() => StoryIntro.Hide();

        public override void Cleanup() { }
    }
}
