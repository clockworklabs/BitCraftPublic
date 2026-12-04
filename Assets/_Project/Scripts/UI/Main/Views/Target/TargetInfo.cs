// using RishUI;
//
//
// namespace BitCraft.UI.Randy
// {
//     public partial class TargetHUD
//     {
//         private partial class TargetInfo : RishElement<TargetInfoProps>
//         {
//             protected override Element Render() => HStack.Create(
//                 className: "flex-grow-1",
//                 gap: 2,
//                 children: new Children
//                 {
//                     Props.portraitContent,
//                     VStack.Create(
//                         className: "flex-grow-1",
//                         gap: 1,
//                         children: new Children
//                         {
//                             HStack.Create(
//                                 children: new Children
//                                 {
//                                     HStack.Create(
//                                         className: new ClassName
//                                         {
//                                             "flex-grow-1",
//                                             "align-items-center",
//                                             "tint-white",
//                                             "text-white",
//                                             "text-drop-shadow",
//                                         },
//                                         gap: 1,
//                                         children: new Children
//                                         {
//                                             Icon.Create(
//                                                 size: 2,
//                                                 symbol: Props.nameIcon),
//                                             H6.Create(text: Props.name)
//                                         }),
//                                     !Props.statusText.IsEmpty
//                                         ? HStack.Create(
//                                             className: new ClassName
//                                             {
//                                                 "align-items-center",
//                                                 "tint-white",
//                                                 "text-white",
//                                             },
//                                             gap: 1,
//                                             children: new Children
//                                             {
//                                                 !Props.statusIcon.IsEmpty
//                                                     ? Icon.Create(
//                                                         size: 2,
//                                                         symbol: Props.statusIcon)
//                                                     : Element.Null,
//                                                 P.Create(text: Props.statusText)
//                                             })
//                                         : Element.Null
//                                 }),
//                             P.Create(className: "text-white",
//                                      text: Props.description),
//                             EffortProgressBar.Create(
//                                 context: UIContext.HUD,
//                                 value: Props.health,
//                                 total: Props.maxHealth,
//                                 color: Props.healthBarColor)
//                         })
//                 });
//         }
//
//         [RishValueType]
//         public struct TargetInfoProps
//         {
//             public Element portraitContent;
//             public RishString nameIcon;
//             public RishString name;
//             public RishString description;
//             public RishString statusIcon;
//             public RishString statusText;
//             public int health;
//             public int maxHealth;
//             public ProgressBar.Color healthBarColor;
//             public Element bottomContent;
//         }
//     }
// }