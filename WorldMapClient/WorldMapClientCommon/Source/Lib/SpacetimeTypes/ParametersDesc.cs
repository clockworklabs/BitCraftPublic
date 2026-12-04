namespace BitCraft.Spacetime
{
    public partial class ParametersDesc
    {
        public static ParametersDesc Values
        {
            get
            {
                return SpacetimeService.Connections.Values.Select(a => a?.Db.ParametersDesc.Version.Find(0))
                                       .FirstOrDefault(a => a != null);
            }
        }
    }
}