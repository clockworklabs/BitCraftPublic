using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEditor;
using RootsContextual = Roots.Contextual;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class AbstractTarget : RishElement<AbstractTargetProps, AbstractTargetState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                UserPrefs.UIOpacity.ValueChanged += SetOpacity;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.UIOpacity.ValueChanged -= SetOpacity;
            }

            protected override Element Render()
            {
                var content = VStack.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        "themed",
                        "text-azure",
                        "top-0",
                        "left-50",
                        "translate-x",
                        "pointer-detection"
                    },
                    gap: 2,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            reversed: true,
                            children: new Children
                            {
                                Image.Create(
                                    className: new ClassName { "target-card", "themed", "tint-paper" },
                                    style: new Style { opacity = State.opacity },
                                    spriteAddress: "UI/target-card-container",
                                    children: new Children
                                    {
                                        Image.Create(
                                            className: new ClassName { "absolute-fill", "themed", "tint-white--5" },
                                            spriteAddress: "UI/target-card-container"),
                                        Image.Create(
                                            className: new ClassName
                                            {
                                                "target-card-rtl",
                                                "absolute-fill",
                                                "my-1",
                                                "mr-1",
                                                "themed",
                                                "tint-sand--5"
                                            },
                                            spriteAddress: "UI/target-card-rtl"),
                                        VStack.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1", "mr-5", "ml-8", "justify-content-center",
                                            },
                                            gap: 2,
                                            children: new Children
                                            {
                                                HStack.Create(
                                                    className: "justify-content-between",
                                                    gap: 3,
                                                    children: new Children
                                                    {
                                                        Property.Create(text: Props.name, icon: Props.icon),
                                                        P.Create(text: Props.primaryInfo)
                                                    }),
                                                Props.progressBar.IsValid
                                                    ? Div.Create(className: "target-progress-bar",
                                                        children: Props.progressBar)
                                                    : FlexibleRTL.Create(
                                                        className: new ClassName
                                                        {
                                                            "target-rtl", "themed", "tint-wine--20"
                                                        }),
                                                Props.secondaryInfo1.IsEmpty && Props.secondaryInfo2.IsEmpty
                                                    ? Element.Null
                                                    : HStack.Create(
                                                        className: Props.secondaryInfo1.IsEmpty
                                                            ? "justify-content-end"
                                                            : "justify-content-between",
                                                        gap: 3,
                                                        children: new Children
                                                        {
                                                            Props.secondaryInfo1.IsEmpty
                                                                ? Element.Null
                                                                : Property.Create(props: Props.secondaryInfo1),
                                                            Props.secondaryInfo2.IsEmpty
                                                                ? Element.Null
                                                                : Property.Create(props: Props.secondaryInfo2)
                                                        })
                                            }),
                                        Props.badge.IsValid
                                            ? Div.Create(
                                                className: new ClassName { "position-absolute", "mt-n1", "mr-n1" },
                                                children: Props.badge)
                                            : Element.Null
                                    }),
                                Div.Create(className: "mr-n5", children: Props.portrait),
                            }),
                        Props.buffsEntityId > 0
                            ? BuffsAndDebuffs.Create(entityId: Props.buffsEntityId)
                            : Element.Null
                    });

                if (Props.entityId <= 0)
                {
                    return content;
                }

                return RootsContextual.Create(
                    normal: content,
                    menu: Menu.Create(entityId: Props.entityId));
            }
        }

        [RishValueType]
        public struct AbstractTargetProps
        {
            public ulong entityId;
            public Element portrait;
            public RishString icon;
            public RishString name;
            public RishString primaryInfo;
            public PropertyProps secondaryInfo1;
            public PropertyProps secondaryInfo2;
            public Element progressBar;
            public Element badge;
            public ulong buffsEntityId;
        }

        [RishValueType]
        public struct AbstractTargetState
        {
            public float opacity;

            [Default]
            private static AbstractTargetState Default => new() { opacity = UserPrefs.UIOpacity };
        }
    }
}