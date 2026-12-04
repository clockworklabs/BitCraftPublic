#if ODIN_INSPECTOR
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;

namespace BitCraft.Onboarding.New
{
    public class OnboardingRichTextboxProcessor<T> : OdinPropertyProcessor<T> where T : OnboardingRichTextbox
    {
        public override void ProcessMemberProperties(List<InspectorPropertyInfo> propertyInfos)
        {
            propertyInfos.AddDelegate("?", TextHelperWindow.Open, new HorizontalGroupAttribute(width: 20));
        }
    }
}
#endif