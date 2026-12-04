using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class HavingTrouble : RishElement
        {
            protected override Element Render() => VStack.Create(
                gap: 3,
                children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            H5.Create(
                                className: "text-sand",
                                text: "Having trouble?"), 
                            FlexibleRTL.Create(
                                className: new ClassName
                                {
                                    "flex-grow-1",
                                    "tint-white--10"
                                },
                                customColor: true)
                        }),
                    P.Create(
                        className: "pointer-detection",
                        text: "Visit our <a href=https://clockworklabs.helpshift.com/hc/en><style=link>support site</style></a> for help with technical issues, gameplay questions, and account assistance",
                        enableRichText: true)
                });
        }
    }
}
