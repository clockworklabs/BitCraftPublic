using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    // TODO: Old copy and paste from Claim MemberContainer. We need to clean RentalTerminal.
    public partial class MemberContainer : RishElement<MemberContainerProps>
    {
        protected override Element Render() => ComplexContainer.Create(
            className: "w-100",
            borderDetails: RTLDetails.VeryComplex(),
            content: VStack.Create(
                className: "p-5",
                gap: 0,
                children: new Children
                {
                    HStack.Create(
                        gap: 3,
                        className: new ClassName
                        {
                            "align-items-center",
                            "justify-content-center",
                        },
                        children: new Children
                        {
                            Portrait.Create(type: Props.portraitType, playerEntityId: Props.memberData.EntityId),
                            VStack.Create(
                                className:"text-middle-left",
                                gap: 2,
                                children: new Children
                                {
                                    H6.Create(text: Props.memberData.UserName, skipI18N: true),
                                    P.Create(text: Props.memberData.Title),
                                })
                        }),
                    Props.content,
                }));
    }

    [RishValueType]
    public struct MemberContainerProps
    {
        public MemberData memberData;
        public Portrait.Type portraitType;
        public Element content;
        public Spacer contentGap;
    }
}