using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class GuidesScreen : RishElement<GuidesScreenProps, GuidesScreenState>
        {
            protected override Element Render() => Element.Null;
        }

        [RishValueType]
        public struct GuidesScreenProps
        {
        }

        [RishValueType]
        public struct GuidesScreenState
        {
        }
    }
}