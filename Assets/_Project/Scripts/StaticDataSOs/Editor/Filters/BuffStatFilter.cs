namespace BitCraft.StaticData
{
    public class BuffStatFilter : StaticDataFilter<Buff.BuffStat>
    {
        protected override string[] Hints => new[] { "Use 'cold' to find buffs that give the Cold Protection stat." };

        public override bool IsMatch(Buff.BuffStat obj, string searchTerm) => obj.statType.ToString().ToLowerInvariant().Contains(searchTerm);
    }
}