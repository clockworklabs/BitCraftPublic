namespace BitCraft
{
    /// <summary>
    /// Progress bar for resource and building placement operations.
    /// Subscribes to placement progress events from T_ResourcePlacement and T_BuildingPlacement.
    /// </summary>
    public class T_PlacementLoadingPanel : T_LoadingProgressPanel
    {
        public void OnEnable()
        {
            T_ResourcePlacement.OnPlacementProgress += OnPlacementProgress;
            T_BuildingPlacement.OnPlacementProgress += OnPlacementProgress;
        }

        public void OnDisable()
        {
            T_ResourcePlacement.OnPlacementProgress -= OnPlacementProgress;
            T_BuildingPlacement.OnPlacementProgress -= OnPlacementProgress;
        }

        private void OnPlacementProgress(float progress)
        {
            UpdateProgress(progress);
        }
    }
}