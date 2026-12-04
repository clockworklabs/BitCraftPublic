using Sirenix.OdinInspector;
using System.Collections;
using UnityEngine;

namespace BitCraft.Audio
{
    public class InteriorTransitionAudioMap : ScriptableObject
    {
        [InfoBox("The entering player hears this 2D sound as they enter a building, before any loading has happened.")]
        public AudioReference EnterBuildingUI;

        [Space, InfoBox("The entering player hears this 2D sound after they've entered a building, and the interior scene has finished loading.")]
        public AudioReference EnteredBuildingUI;

        [Space, InfoBox("The exiting player hears this 2D sound as they exit a building before any loading.")]
        public AudioReference ExitBuildingUI;

        [Space, InfoBox("The exiting player hears this 2D sound after they've exited a building, and the outside scene has finished loading.")]
        public AudioReference ExitedBuildingUI;

        [Space, InfoBox("When another player enters a building near us, we hear this SFX from the doorway.")]
        public AudioReference OtherEntersBuildingSFX;

        [Space, InfoBox("When another player has entered the building we're in, we hear this SFX from the doorway.")]
        public AudioReference OtherEnteredBuildingSFX;

        [Space, InfoBox("When another player exits the building we're in, we hear this SFX from the doorway.")]
        public AudioReference OtherExitsBuildingSFX;

        [Space, InfoBox("When another player has exited a building into the world near us, we hear this SFX from the doorway.")]
        public AudioReference OtherExitedBuildingSFX;

        [Space(30)]
        [InfoBox("The entering player hears this 2D sound as they enter ruins, before any loading has happened.")]
        public AudioReference EnterRuinsUI;

        [Space, InfoBox("The entering player hears this 2D sound after they've entered ruins, and the interior scene has finished loading.")]
        public AudioReference EnteredRuinsUI;

        [Space, InfoBox("The exiting player hears this 2D sound as they exit ruins before any loading.")]
        public AudioReference ExitRuinsUI;

        [Space, InfoBox("The exiting player hears this 2D sound after they've exited ruins, and the outside scene has finished loading.")]
        public AudioReference ExitedRuinsUI;

        [Space, InfoBox("When another player enters ruins near us, we hear this SFX from the doorway.")]
        public AudioReference OtherEntersRuinsSFX;

        [Space, InfoBox("When another player has entered ruins we're in, we hear this SFX from the doorway.")]
        public AudioReference OtherEnteredRuinsSFX;

        [Space, InfoBox("When another player exits ruins we're in, we hear this SFX from the doorway.")]
        public AudioReference OtherExitsRuinsSFX;

        [Space, InfoBox("When another player has exited ruins into the world near us, we hear this SFX from the doorway.")]
        public AudioReference OtherExitedRuinsSFX;
    }
}