using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class GeographyScreen : RishElement<GeographyScreenProps, GeographyScreenState>
        {
            protected override Element Render() => Element.Null;
        }

        [RishValueType]
        public struct GeographyScreenProps
        {
        }

        [RishValueType]
        public struct GeographyScreenState
        {
        }
    }
}