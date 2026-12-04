namespace BitCraft.UI.Randy
{
    public static class TierExtensions
    {
        public static string GetIcon(this Tier tier) => tier.v switch
        {
            0 => BasicIcons.Claim,
            1 => SimplifiedIcons.Tier1,
            2 => SimplifiedIcons.Tier2,
            3 => SimplifiedIcons.Tier3,
            4 => SimplifiedIcons.Tier4,
            5 => SimplifiedIcons.Tier5,
            6 => SimplifiedIcons.Tier6,
            7 => SimplifiedIcons.Tier7,
            8 => SimplifiedIcons.Tier8,
            9 => SimplifiedIcons.Tier9,
            10 => SimplifiedIcons.Tier10
        };
    }
}