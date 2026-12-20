using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRecruitmentTab
    {
        public partial class Tile : RishElement<TileProps>
        {
            protected override Element Render() => MediumTile.Create(
                type: MediumTile.TileType.Number,
                number: $"{Props.count}",
                title: $"Level {{0}}+|~{Props.requiredLevel}",
                body: "Openings",
                disabled: Props.localPlayerPermissions < ClaimMemberPermissionsCode.Officer && (Props.localPlayerPermissions >= ClaimMemberPermissionsCode.Member || Props.localPlayerLevel < Props.requiredLevel),
                action: OnAction);

            private void OnAction() => Props.action?.Invoke(Props.entityId);
        }

        [RishValueType]
        public struct TileProps
        {
            public ulong entityId;
            public int requiredLevel;
            public int count;
            public int localPlayerLevel;
            public ClaimMemberPermissionsCode localPlayerPermissions;

            [IgnoreComparison]
            public Action<ulong> action;
        }
    }
}