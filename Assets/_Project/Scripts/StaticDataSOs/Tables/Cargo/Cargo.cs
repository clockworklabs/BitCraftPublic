using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class Cargo : StaticDataScriptableObject<CargoDesc>
    {
        [StaticDataFilterable, RenameAssetField]
        public string cargoName;

        [TextArea, StaticDataFilterable]
        public string description;

        [StaticDataFilterable]
        public int tier;

        [StaticDataFilterable]
        public string tag;

        [StaticDataFilterable]
        public Rarity rarity;

        public int volume;

        public SecondaryKnowledge secondaryKnowledge;

        public string groundModelAssetName;

        public string carriedModelAssetName;

        public string iconAssetName;

        public float movementModifier;

        public bool blocksPath;

        public List<Cargo> onDestroyYieldCargos;

        public float pickupTime;

        public float placeTime;

        public float despawnTime;

        public string pickupAnimationStart;

        public string pickupAnimationEnd;

        public string dropAnimationStart;

        public string dropAnimationEnd;

        public string animatorState;

        public bool notPickupable;

        [Tooltip("If enabled, this cargo cannot be stored inside building inventories.")]
        public bool cannotStoreInBuildings = false;

        [Tooltip("If enabled, this cargo cannot be stored inside deployable inventories.")]
        public bool cannotStoreInDeployables = false;

        [StaticDataFilterable, Tooltip("Prevents new marketplace buy and sell listings. Existing orders can still be filled.")]
        public bool cannotListOnMarketplace;

        public override string DisplayName => cargoName;

        protected override CargoDesc ToSats()
        {
            return new CargoDesc()
            {
                Id = id,
                Name = cargoName,
                Description = description,
                Volume = volume,
                SecondaryKnowledgeId = secondaryKnowledge != null ? secondaryKnowledge.id : default,
                ModelAssetName = groundModelAssetName,
                IconAssetName = iconAssetName,
                CarriedModelAssetName = carriedModelAssetName,
                PickUpAnimationStart = pickupAnimationStart,
                PickUpAnimationEnd = pickupAnimationEnd,
                DropAnimationStart = dropAnimationStart,
                DropAnimationEnd = dropAnimationEnd,
                PickUpTime = pickupTime,
                PlaceTime = placeTime,
                AnimatorState = animatorState,
                MovementModifier = movementModifier,
                BlocksPath = blocksPath,
                OnDestroyYieldCargos = onDestroyYieldCargos?.Select(c => c.id).ToList(),
                DespawnTime = despawnTime,
                Tier = tier,
                Tag = tag,
                Rarity = rarity,
                NotPickupable = notPickupable,
                CannotStoreInBuildings = cannotStoreInBuildings,
                CannotStoreInDeployables = cannotStoreInDeployables,
                CannotListOnMarketplace = cannotListOnMarketplace,
            };
        }

        public override Action<List<CargoDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportCargoDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_cargo_desc";
        }

        public override object GetPrimaryKey(CargoDesc sat)
        {
            return sat.Id;
        }

    }
}

