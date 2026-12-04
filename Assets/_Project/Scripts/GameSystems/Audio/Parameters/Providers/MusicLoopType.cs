using System;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace BitCraft.Audio.Params
{
    public class MusicLoopType : ParamProvider
    {
        public enum Phase
        {
            LoopA,
            LoopB,
            LoopC,
            LoopD,
            Silence,
        }

        [SerializeField]
        private float loopACooldown;

        [SerializeField]
        private float phaseTimeMin, phaseTimeMax;

        [SerializeField]
        private float silencePhaseTimeMin, silencePhaseTimeMax;

        public override string OutputDescription => "Outputs Loop_A,B,C,D, or silence depending on how long we've been in a biome.";

        private const string LoopA = "Loop_A";
        private const string LoopB = "Loop_B";
        private const string LoopC = "Loop_C";
        private const string LoopD = "Loop_D";
        private const string LoopSilence = "Loop_Silence";

        [ShowInInspector, ReadOnly]
        private Phase _phase = Phase.LoopB;
        [ShowInInspector, ReadOnly]
        private float _timeInPhase;
        [ShowInInspector, ReadOnly]
        private float _timeToNextLoop;
        [ShowInInspector, ReadOnly]
        private string _biomeParam;

        // Maps biomeParams to the timestamp loop A was last played for that biome. Used to manage LoopA cooldowns.
        private Dictionary<string, float> _loopALastPlayed = new();

        protected override float DefaultTickInterval => 1.0f;

        protected override ParamProvider CreateClone()
        {
            return new MusicLoopType
            {
                phaseTimeMin = phaseTimeMin,
                phaseTimeMax = phaseTimeMax,
                silencePhaseTimeMin = silencePhaseTimeMin,
                silencePhaseTimeMax = silencePhaseTimeMax,
                loopACooldown = loopACooldown
            };
        }

        protected override void Start()
        {
            EnteredNewBiome(BiomeMusic.BiomeOutput);
        }

        protected override void OnEnabled()
        {
            base.OnEnabled();
            BiomeMusic.OnBiomeMusicChanged += OnBiomeMusicParamChanged;
        }

        protected override void OnDisabled()
        {
            base.OnDisabled();
            BiomeMusic.OnBiomeMusicChanged -= OnBiomeMusicParamChanged;
        }

        protected override void Update(float dt)
        {
            var actualBiome = BiomeMusic.BiomeOutput;
            if (_biomeParam != actualBiome)
            {
                EnteredNewBiome(actualBiome);
            }

            _timeInPhase += dt;
            if (_timeInPhase > _timeToNextLoop)
            {
                NextPhase();
            }
        }

        private void OnBiomeMusicParamChanged(string oldParam, string newParam, BiomeMusic.SwitchReason reason)
        {
            var startFromA = oldParam == BiomeMusic.OutputNone &&
                             reason == BiomeMusic.SwitchReason.OverworldBiomeTraversal;
            EnteredNewBiome(newParam, startFromA);
        }

        /// <summary>
        /// We always start biome music from LoopB, but if you naturally walk from one biome to another, we want to
        /// do loopA. This will make LoopA more special, since we'll now no longer hear it every time we log into a
        /// biome, only exploration will get us loopA.
        /// </summary>
        private void EnteredNewBiome(string biomeParam, bool startFromA = false)
        {
            _timeInPhase = 0;
            _biomeParam = biomeParam;
            _timeToNextLoop = Random.Range(phaseTimeMin, phaseTimeMax);
            _phase = GetActualPhase(startFromA ? Phase.LoopA : Phase.LoopB);
            SetParam(GetParamString());
        }

        private void NextPhase()
        {
            if (_phase == Phase.Silence)
            {
                _phase = Phase.LoopD;
            }
            else
            {
                _phase = (Phase)((int)_phase + 1);
            }

            _timeInPhase = 0;
            if (_phase == Phase.Silence)
            {
                _timeToNextLoop = Random.Range(silencePhaseTimeMin, silencePhaseTimeMax);
            }
            else
            {
                _timeToNextLoop = Random.Range(phaseTimeMin, phaseTimeMax);
            }

            SetParam(GetParamString());
        }

        private Phase GetActualPhase(Phase attemptedPhase)
        {
            if (attemptedPhase != Phase.LoopA)
            {
                return attemptedPhase;
            }

            var currentTime = Time.time;
            var canPlay = true;
            if (_loopALastPlayed.TryGetValue(_biomeParam, out var lastPlayed))
            {
                canPlay = lastPlayed + loopACooldown < currentTime;
            }

            if (!canPlay)
            {
                return Phase.LoopB;
            }

            _loopALastPlayed[_biomeParam] = currentTime;
            return Phase.LoopA;
        }

        private string GetParamString()
        {
            return _phase switch
            {
                Phase.LoopA => LoopA,
                Phase.LoopB => LoopB,
                Phase.LoopC => LoopC,
                Phase.LoopD => LoopD,
                Phase.Silence => LoopSilence,
                _ => throw new ArgumentOutOfRangeException()
            };
        }

        [Button]
        private void DebugSkip()
        {
            _timeInPhase = 9999;
        }
    }
}