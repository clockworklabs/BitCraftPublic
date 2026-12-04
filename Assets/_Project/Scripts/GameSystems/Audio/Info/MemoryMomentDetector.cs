using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BitCraft.Audio
{
    public class MemoryMomentDetector : MonoBehaviour
    {
        public enum MomentType
        {
            Travelers,
            OceanTravel,
            AncientRuins,
        }
        [Serializable]
        public struct MemoryMomentDuration
        {
            [HorizontalGroup]
            public MomentType moment;

            [HorizontalGroup]
            public float duration;
        }

        public static event Action<MomentType> OnMemoryMomentStart;
        public static event Action<MomentType> OnMemoryMomentEnd;
        public static bool InMoment => _playingMoment != null;
        private static MomentType? _playingMoment;

        [SerializeField]
        private InteriorInstance firstTempleInterior;

        [SerializeField, ListDrawerSettings(ListElementLabelName = "moment")]
        private List<MemoryMomentDuration> durations;

        [SerializeField]
        private float travelerTriggerChancePerInteraction = 0.01f;

        [SerializeField]
        private float oceanTravelTriggerChancePerSec = 0.0001f;

        private const float CheckTimeInterval = 1.0f;
        private const string PlayerPrefPrefix = "MM_MomentTriggered_";

        private Coroutine _momentRoutine;

        private void Start()
        {
            DialogueContext.OnShow += OnDialogueShow;
            Dimensions.OnAfterDimensionChanged += OnAfterDimensionChange;

            StartCoroutine(CheckMomentsRoutine());
        }

        private IEnumerator CheckMomentsRoutine()
        {
            while (true)
            {
                CheckOceanMoment();
                yield return new WaitForSeconds(CheckTimeInterval);
            }
        }

        private void CheckOceanMoment()
        {
            var tiles = SurroundingTileSampler.Instance.Summary;
            var awayFromShore = 1.0f * tiles.GetTileCount(SurroundingTileSampler.TileType.Water) / tiles.TotalTiles > 0.9f;

            if (IsPlayerOnBoat() && awayFromShore)
            {
                var gotLucky = Random.value <= oceanTravelTriggerChancePerSec * CheckTimeInterval;
                if (!HasTriggeredBefore(MomentType.OceanTravel) || gotLucky)
                {
                    StartMoment(MomentType.OceanTravel);
                }
            }
            else
            {
                StopMomentIfPlaying(MomentType.OceanTravel);
            }
        }

        // Check temple (AncientRuins) moment
        private void OnAfterDimensionChange(DimensionDescriptionState sourcedimension, DimensionDescriptionState targetDimension)
        {
            if (targetDimension == null)
            {
                return;
            }

            if (targetDimension.InteriorInstanceId == firstTempleInterior.id && !HasTriggeredBefore(MomentType.AncientRuins))
            {
                StartMoment(MomentType.AncientRuins);
            }
        }

        // Check traveler moment
        private void OnDialogueShow(DialogueSource speaker)
        {
            if (speaker is DialogueSource.Unknown or DialogueSource.Wisp)
            {
                return;
            }

            var gotLucky = Random.value <= travelerTriggerChancePerInteraction;
            if (!HasTriggeredBefore(MomentType.Travelers) || gotLucky)
            {
                StartMoment(MomentType.Travelers);
            }
        }

        private void StartMoment(MomentType moment)
        {
            if (InMoment)
            {
                return;
            }

            _momentRoutine = StartCoroutine(MomentRoutine(moment));
            PlayerPrefs.SetInt(GetPlayerPrefString(moment), 1);
        }

        private IEnumerator MomentRoutine(MomentType moment)
        {
            _playingMoment = moment;
            OnMemoryMomentStart?.Invoke(moment);
            var duration = durations.FirstOrDefault(d => d.moment == moment).duration;

            yield return new WaitForSeconds(duration > 0 ? duration : 1.0f);

            _playingMoment = null;
            OnMemoryMomentEnd?.Invoke(moment);
        }

        private void StopMomentIfPlaying(MomentType moment)
        {
            if (moment != _playingMoment)
            {
                return;
            }

            if (_momentRoutine != null)
            {
                StopCoroutine(_momentRoutine);
            }

            _playingMoment = null;
            OnMemoryMomentEnd?.Invoke(moment);
        }

        private bool IsPlayerOnBoat()
        {
            if (Player.Local == null)
            {
                return false;
            }

            if (Player.Local.Deployable == null)
            {
                return false;
            }
            return Player.Local.Deployable.Description?.DeployableType == DeployableType.Boat;
        }
        private bool HasTriggeredBefore(MomentType moment) => PlayerPrefs.GetInt(GetPlayerPrefString(moment), 0) == 1;
        private string GetPlayerPrefString(MomentType moment) => $"{PlayerPrefPrefix}{moment}";

        #region Debug
        [Button] private void DebugTriggerMoment(MomentType moment) => StartMoment(moment);
        [Button] private void DebugClearFirstTrigger(MomentType moment) => PlayerPrefs.SetInt(GetPlayerPrefString(moment), 0);
        #endregion
    }
}