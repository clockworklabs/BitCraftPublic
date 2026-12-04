using BitCraft.Spacetime;

namespace BitCraft.Audio
{
    public class InteriorTransitionAudio
    {
        private enum Direction { Enter, Exit }
        private enum Timing { Before, After }
        private enum InteriorType { Ruins, Building }

        private InteriorTransitionAudioMap map;

        public InteriorTransitionAudio(InteriorTransitionAudioMap map)
        {
            this.map = map;

            Dimensions.OnBeforeDimensionChange += OnBeforeDimensionChange;
            Dimensions.OnAfterDimensionChanged += OnAfterDimensionChanged;
        }

        private void OnBeforeDimensionChange(DimensionDescriptionState currentDimension, DimensionDescriptionState targetDimension)
        {
            if (currentDimension == null || targetDimension == null)
                return;

            if (currentDimension.DimensionId == targetDimension.DimensionId)
                return;

            PlayAudioForDimensionChange(currentDimension.DimensionType, targetDimension.DimensionType, Timing.Before);
        }

        private void OnAfterDimensionChanged(DimensionDescriptionState currentDimension, DimensionDescriptionState targetDimension)
        {
            if (currentDimension == null || targetDimension == null)
                return;

            if (currentDimension.DimensionId == targetDimension.DimensionId)
                return;

            PlayAudioForDimensionChange(currentDimension.DimensionType, targetDimension.DimensionType, Timing.After);
        }

        private void PlayAudioForDimensionChange(DimensionType from, DimensionType to, Timing timing)
        {
            if (from == to)
                return;

            AudioReference audio = default;
            switch (to)
            {
                case DimensionType.AncientRuin:
                case DimensionType.Dungeon:
                    audio = GetAudioForEvent(Direction.Enter, InteriorType.Ruins, timing);
                    break;

                case DimensionType.BuildingInterior:
                    audio = GetAudioForEvent(Direction.Enter, InteriorType.Building, timing);
                    break;

                case DimensionType.Overworld:
                    if (from == DimensionType.AncientRuin || from == DimensionType.Dungeon)
                        audio = GetAudioForEvent(Direction.Exit, InteriorType.Ruins, timing);

                    if (from == DimensionType.BuildingInterior)
                        audio = GetAudioForEvent(Direction.Exit, InteriorType.Building, timing);
                    break;
            }

            Audio.PlayOneShot(audio);
        }

        private AudioReference GetAudioForEvent(Direction direction, InteriorType interior, Timing timing)
        {
            switch (direction, interior, timing)
            {
                case (Direction.Enter, InteriorType.Ruins, Timing.Before):
                    return map.EnterRuinsUI;

                case (Direction.Enter, InteriorType.Ruins, Timing.After):
                    return map.EnteredRuinsUI;

                case (Direction.Exit, InteriorType.Ruins, Timing.Before):
                    return map.ExitRuinsUI;

                case (Direction.Exit, InteriorType.Ruins, Timing.After):
                    return map.ExitedRuinsUI;

                case (Direction.Enter, InteriorType.Building, Timing.Before):
                    return map.EnterBuildingUI;

                case (Direction.Enter, InteriorType.Building, Timing.After):
                    return map.EnteredBuildingUI;

                case (Direction.Exit, InteriorType.Building, Timing.Before):
                    return map.ExitBuildingUI;

                case (Direction.Exit, InteriorType.Building, Timing.After):
                    return map.ExitedBuildingUI;
            }

            return default;
        }
    }
}