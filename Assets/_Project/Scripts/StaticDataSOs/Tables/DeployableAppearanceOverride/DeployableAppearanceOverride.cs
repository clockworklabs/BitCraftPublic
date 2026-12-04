using System;
using System.Collections.Generic;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public class DeployableAppearanceOverride : StaticDataScriptableObject<DeployableAppearanceOverrideDesc>
    {
        public Collectible collectible;

        [StaticDataFilterable]
        public List<string> affectedModelAddresses = new();

        public string modelAddress;

        public string iconAssetName;

        public override string DisplayName => collectible != null ? collectible.DisplayName : $"Deployable Appearance Override {id}";

        protected override DeployableAppearanceOverrideDesc ToSats()
        {
            var affectedModels = affectedModelAddresses ?? new List<string>();

            return new DeployableAppearanceOverrideDesc
            {
                Id = id,
                CollectibleId = collectible?.id ?? 0,
                // Keep populating the legacy column for compatibility with older clients and servers.
                AffectedModelAddress = affectedModels.Count > 0 ? affectedModels[0] ?? string.Empty : string.Empty,
                ModelAddress = modelAddress ?? string.Empty,
                IconAssetName = iconAssetName ?? string.Empty,
                AffectedModelAddresses = affectedModels,
            };
        }

        public override Action<System.Collections.Generic.List<DeployableAppearanceOverrideDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportDeployableAppearanceOverrideDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_deployable_appearance_override_desc";
        }

        public override object GetPrimaryKey(DeployableAppearanceOverrideDesc sat)
        {
            return sat.Id;
        }
    }
}