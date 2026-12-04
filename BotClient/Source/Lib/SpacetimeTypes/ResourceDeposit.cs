namespace BitCraft.Spacetime
{
    public partial class ResourceState
    {

        // cache footprint, and corresponding resource center and direction of when it was computed
        private (SmallHexTile center, int direction, bool inited) _position = (default, 0, false);
        private List<(SmallHexTile, FootprintType)> _footprint;
        
        public List<(SmallHexTile, FootprintType)> Footprint(DbConnection regionConnection, SmallHexTile center)
        {
            var resourceDesc = regionConnection.Db.ResourceDesc.Id.Find(ResourceId);
            
            // This doesn't return the footprint from the GameState but rather recomputes it based on static data.
            // This isn't exactly correct, but unfortunately using the GameState Footprint breaks the "PseudoBuildings"
            // that we use to preview a new building when it's being placed
            if (resourceDesc != null && resourceDesc.Footprint.Any())
            {
                if (!_position.inited || _position.center != center || _position.direction != DirectionIndex)
                {
                    _position = (center, DirectionIndex, true);
                    _footprint = resourceDesc.Footprint
                        .Select(footprintTile =>
                        {
                            return (new SmallHexTile(center.Coordinates.X + footprintTile.X, center.Coordinates.Z + footprintTile.Z, center.Dimension).RotateAround(
                                        center, DirectionIndex / 2), (FootprintType)footprintTile.FootprintType);
                        }).ToList();
                }
                return _footprint;
            }

            return null;
        }
    }
}



