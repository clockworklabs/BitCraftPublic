using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace BitCraft.Multiplatform.TextMeshPro
{
    public class BuildPreprocessor : IPreprocessBuildWithReport
    {
        public int callbackOrder { get; }

        public void OnPreprocessBuild(BuildReport report)
        {
            StyleSheetManager.Setup((Platform)report.summary.platform);
        }
    }
}