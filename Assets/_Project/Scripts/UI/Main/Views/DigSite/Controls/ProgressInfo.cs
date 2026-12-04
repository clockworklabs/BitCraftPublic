using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class DigSiteModal
    {
        public partial class ProgressInfo : RishElement<DigSiteProgressInfoProps>
        {
            protected override Element Render()
            {
                string headerText;
                string elevationText;

                var dir = Props.finalDigElevation - Props.elevation;
                
                switch (dir)
                {
                    case > 0:
                        headerText = "Increase to";
                        elevationText = $"{Props.finalDigElevation}";
                        break;
                    case < 0:
                        headerText = "Decrease to";
                        elevationText = $"{Props.finalDigElevation}";
                        break;
                    default:
                        headerText = "Choose a direction";
                        elevationText = string.Empty;
                        break;
                }

                return VStack.Create(
                    gap: 2,
                    className: new ClassName
                    {
                        "dig-site-progress-info",
                        "align-items-center",
                        "align-self-stretch"
                    },
                    children: new Children
                    {
                        H5.Create(text: headerText),
                        Props.finalDigElevation != Props.elevation
                            ? H3.Create(
                                text: elevationText)
                            : Element.Null,
                        Props.finalDigElevation != Props.elevation
                            ? EffortProgressBar.Create(
                                className: "align-self-stretch",
                                context: UIContext.Modal,
                                value: Props.completedEffort,
                                total: Props.totalEffort)
                            : Element.Null
                    });
            }
        }

        [RishValueType]
        public struct DigSiteProgressInfoProps
        {
            public short elevation;
            public int finalDigElevation;
            public int completedEffort;
            public int totalEffort;
        }
    }
}