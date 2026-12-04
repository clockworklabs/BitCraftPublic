using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace BitCraft.Multiplatform.TextMeshPro
{
    public class BuildPostprocessor : IPostprocessBuildWithReport
    {
        public int callbackOrder { get; }

        public void OnPostprocessBuild(BuildReport report)
        {
            StyleSheetManager.Clear();
        }
    }
}