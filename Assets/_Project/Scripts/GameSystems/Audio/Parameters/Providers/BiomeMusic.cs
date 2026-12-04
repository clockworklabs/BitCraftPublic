using System;
using System.Collections;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;
using Biome = BitCraft.Spacetime.Biome;

namespace BitCraft.Audio.Params
{
    public class BiomeMusic : ParamProvider
    {
        public enum SwitchReason
        {
            OverworldBiomeTraversal,
            Teleport,
            MemoryMoment
        }

        [SerializeField]
        private float cooldown = 30.0f;

        [SerializeField]
        private float leaveBiomeDuration = 15.0f;

        [SerializeField]
        private Building ruinedTownBuilding;

        [SerializeField]
        private int ruinedTownTier;

        [SerializeField]
        private float switchTime = 10.0f;

        public static string BiomeOutput = OutputNone;
        public static int ClaimTier = -1;

        public delegate void BiomeMusicChangeHandler(string oldParam, string newParam, SwitchReason reason);
        public static event BiomeMusicChangeHandler OnBiomeMusicChanged;

        [ShowInInspector, ReadOnly]
        private float _timeSinceLastSwitch;
        [ShowInInspector, ReadOnly]
        private float _timeOutOfOutputBiome;
        private string _previouslyOutputParam = OutputNone;
        [ShowInInspector, ReadOnly, BoxGroup("Gentle Switch")]
        private string _gentleSwitchTarget;
        [ShowInInspector, ReadOnly, BoxGroup("Gentle Switch")]
        private float _gentleSwitchTimeRemaining;
        private SwitchReason _gentleSwitchReason;
        private bool _doImmediateSwitchAfterLoad;
        private bool _retainMusicAfterLoad;

        public const string OutputNone = "None";
        public const string OutputLogin = "Login";
        public const string OutputRuins = "Ruins";
        public const string OutputSettlement = "Settlement";
        public const string OutputMemoryMoment = "MemoryMoment";
        private static readonly string DevBiome = Biome.Dev.ToString();

        public override string OutputDescription =>
            $"Outputs which biome music should play. Each time the biome changes, the cooldown ({cooldown:0.0}s) resets and " +
            $"the biome cannot change until the cooldown is ready again. Additionally, the player needs to be " +
            $"out of the current biome for a particular duration ({leaveBiomeDuration:0.0}s) before a change can trigger. " +
            $"Music will go silent for {switchTime:0.0}s when switching biome music. " +
            $"Will instantly change upon entering or exiting a ruin. " +
            $"\n\nPossible outputs are {OutputNone}, {OutputLogin}, {OutputRuins}, {OutputSettlement}, " +
            $"{OutputMemoryMoment}, {string.Join(", ", Enum.GetNames(typeof(Biome)))}";

        protected override float DefaultTickInterval => 1.0f;

        protected override ParamProvider CreateClone()
        {
            var clone = new BiomeMusic();
            clone.cooldown = cooldown;
            clone.leaveBiomeDuration = leaveBiomeDuration;
            clone.ruinedTownBuilding = ruinedTownBuilding;
            clone.ruinedTownTier = ruinedTownTier;
            clone.switchTime = switchTime;
            return clone;
        }

        protected override void Start()
        {
            SetParamImmediate(OutputLogin, SwitchReason.Teleport);
        }

        protected override void OnEnabled()
        {
            GameInitializer.OnLoadingScreenEnd += OnLoadScreenEnd;
            Dimensions.OnAfterDimensionChanged += OnAfterDimensionChange;
        }

        protected override void OnDisabled()
        {
            GameInitializer.OnLoadingScreenEnd -= OnLoadScreenEnd;
            Dimensions.OnAfterDimensionChanged -= OnAfterDimensionChange;
        }

        protected override void Update(float dt)
        {
            var param = GetActualBiomeParam();
            TickTimers(param, dt);

            if (MemoryMomentDetector.InMoment)
            {
                SetParamImmediate(OutputMemoryMoment, SwitchReason.MemoryMoment);
                return;
            }

            if (_gentleSwitchTimeRemaining > 0)
            {
                DoGentleSwitchLogic(param, dt);
                return;
            }

            var spentLongTimeOutOfBiome = _timeOutOfOutputBiome >= leaveBiomeDuration;
            if (spentLongTimeOutOfBiome)
            {
                StartGentleSwitch(SwitchReason.OverworldBiomeTraversal);
            }
        }

        private void DoGentleSwitchLogic(string switchTarget, float dt)
        {
            // A gentle switch is only allowed to complete once the big cooldown is ready as well.
            // This way, if we leave an area, the music goes silent immediately, then stay silent until the cooldown is ready.
            var cooldownReady = _timeSinceLastSwitch >= cooldown;

            if (!cooldownReady || switchTarget != _gentleSwitchTarget)
            {
                _gentleSwitchTarget = switchTarget;
                _gentleSwitchTimeRemaining = switchTime;
            }

            _gentleSwitchTimeRemaining -= dt;
            if (_gentleSwitchTimeRemaining > 0)
            {
                return;
            }

            SetParamImmediate(_gentleSwitchTarget, _gentleSwitchReason);
        }

        private string GetActualBiomeParam()
        {
            switch (Dimensions.CurrentDimension.DimensionType)
            {
                case DimensionType.Overworld:
                    return IsInClaim() ? OutputSettlement : GetBiomeFromTiles();

                case DimensionType.BuildingInterior:
                    return string.IsNullOrEmpty(_previouslyOutputParam) ? OutputNone : _previouslyOutputParam;

                case DimensionType.AncientRuin or DimensionType.Dungeon:
                    return OutputRuins;
            }
            return OutputNone;
        }

        private void TickTimers(string paramTarget, float dt)
        {
            _timeSinceLastSwitch += dt;
            var inDifferentBiome = paramTarget != _previouslyOutputParam;
            if (inDifferentBiome)
            {
                _timeOutOfOutputBiome += dt;
            }
            else
            {
                _timeOutOfOutputBiome = 0;
            }
        }

        private bool IsInClaim()
        {
            var claim = ClaimState.GetClaimDescOnTile(Player.Local.SmallHexTileCoordinates);
            ClaimTier = ClaimTechState.Get(claim?.EntityId ?? 0)?.Tier ?? -1;

            // Is it a ruined town?
            if (ClaimTier == 0
                && BuildingState.TryGet(claim.OwnerBuildingEntityId, out var buildingState)
                && buildingState.BuildingDescriptionId == ruinedTownBuilding.id)
            {
                ClaimTier = ruinedTownTier;
            }

            var inClaim = claim != null && ClaimTier > 0;
            return inClaim;
        }

        private void StartGentleSwitch(SwitchReason reason)
        {
            SetParamImmediate(OutputNone, reason);
            _gentleSwitchTarget = GetActualBiomeParam();
            _gentleSwitchTimeRemaining = switchTime;
            _gentleSwitchReason = reason;
        }

        private void SetParamImmediate(string param, SwitchReason reason)
        {
            if (_previouslyOutputParam.Equals(param))
            {
                return;
            }

            var old = _previouslyOutputParam;

            _timeSinceLastSwitch = param != OutputNone ? 0 : _timeSinceLastSwitch;
            _previouslyOutputParam = param;
            BiomeOutput = param;
            _gentleSwitchTimeRemaining = 0;
            SetParam(param);

            OnBiomeMusicChanged?.Invoke(old, param, reason);
        }

        private string GetBiomeFromTiles()
        {
            if (Dimensions.CurrentDimension == null)
            {
                return DevBiome;
            }

            var biomeVals = Enum.GetValues(typeof(Biome));

            Biome mainBiome = default;
            int mainBiomeTiles = -1;

            foreach (var biomeObj in biomeVals)
            {
                var biome = (Biome)biomeObj;
                int count = SurroundingTileSampler.Instance.Summary.GetBiomeCount(biome);

                if (count > mainBiomeTiles)
                {
                    mainBiomeTiles = count;
                    mainBiome = biome;
                }
            }

            return mainBiome.ToString();
        }

        private void OnLoadScreenEnd()
        {
            var immediate = _doImmediateSwitchAfterLoad || GameInitializer.IsFirstInit;
            _doImmediateSwitchAfterLoad = false;

            if (_retainMusicAfterLoad)
            {
                _retainMusicAfterLoad = false;
                return;
            }

            if (immediate)
            {
                // Give the surrounding tile sampler a bit of time to gather data.
                SharedGameObject.Instance.StartCoroutine(SetImmediateAfterDelay(1.0f));
                IEnumerator SetImmediateAfterDelay(float seconds)
                {
                    yield return new WaitForSeconds(seconds);
                    SetParamImmediate(GetActualBiomeParam(), SwitchReason.Teleport);
                }
                return;
            }

            // Gentle switch here helps with:
            // - Exiting ruins: Our position is messed up for a while, so the surrounding tile sampler can be wrong.
            // - Teleporting home: An instant transition from biome A to B is bad, we need silence in between.
            StartGentleSwitch(SwitchReason.Teleport);
        }

        private void OnAfterDimensionChange(DimensionDescriptionState sourceDimension, DimensionDescriptionState targetDimension)
        {
            var from = sourceDimension.DimensionType;
            var to = targetDimension.DimensionType;

            if (from == to)
            {
                return;
            }

            if (to == DimensionType.AncientRuin || to == DimensionType.Dungeon)
            {
                _doImmediateSwitchAfterLoad = true;
                return;
            }

            if (from == DimensionType.BuildingInterior || to == DimensionType.BuildingInterior)
            {
                _retainMusicAfterLoad = true;
            }
        }
    }
}