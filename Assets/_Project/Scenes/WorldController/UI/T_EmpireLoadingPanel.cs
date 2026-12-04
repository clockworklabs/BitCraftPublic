namespace BitCraft
{
    /// <summary>
    /// Progress bar for empire coverage operations (land detection, empire generation).
    /// Subscribes to CoverageDistribution.OnProgress.
    /// </summary>
    public class T_EmpireLoadingPanel : T_LoadingProgressPanel
    {
        public void OnEnable()
        {
            CoverageDistribution.OnProgress += OnCoverageProgress;
        }

        public void OnDisable()
        {
            CoverageDistribution.OnProgress -= OnCoverageProgress;
        }

        private void OnCoverageProgress(float progress)
        {
            UpdateProgress(progress);
        }
    }
}