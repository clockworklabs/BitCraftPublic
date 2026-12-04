using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab ColorsTab => new Tab { title = "Colors", modalContent = ColorsPlayground.Create() };

        public partial class ColorsPlayground : RishElement
        {
            public enum PrimaryBlues
            {
                Foam,
                Cloud,
                Sea,
                Azure,
                Indigo,
                Count
            }
            public enum PrimaryBrowns
            {
                White,
                Paper,
                Sand,
                Gold,
                Butter,
                Count
            }
            public enum PrimaryPurples
            {
                Jasmine,
                Lavender,
                Royal,
                Raisin,
                Wine,
                Count
            }
            public enum SecondaryReds
            {
                Pink,
                Red,
                Maroon,
                Count
            }
            public enum SecondaryYellows
            {
                Mustard,
                Yellow,
                Mud,
                Count
            }
            public enum SecondaryGreens
            {
                Lime,
                Green,
                Mint,
                Count
            }
            protected override Element Render()
            {
                var primaryBlues = new Children();
                for (int i = 0, n = (int)PrimaryBlues.Count; i < n; i++)
                {
                    var value = (PrimaryBlues)i;
                    primaryBlues.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }
                var primaryBrowns = new Children();
                for (int i = 0, n = (int)PrimaryBrowns.Count; i < n; i++)
                {
                    var value = (PrimaryBrowns)i;
                    primaryBrowns.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }
                var primaryPurples = new Children();
                for (int i = 0, n = (int)PrimaryPurples.Count; i < n; i++)
                {
                    var value = (PrimaryPurples)i;
                    primaryPurples.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }
                var secondaryReds = new Children();
                for (int i = 0, n = (int)SecondaryReds.Count; i < n; i++)
                {
                    var value = (SecondaryReds)i;
                    secondaryReds.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }
                var secondaryYellows = new Children();
                for (int i = 0, n = (int)SecondaryYellows.Count; i < n; i++)
                {
                    var value = (SecondaryYellows)i;
                    secondaryYellows.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }
                var secondaryGreens = new Children();
                for (int i = 0, n = (int)SecondaryGreens.Count; i < n; i++)
                {
                    var value = (SecondaryGreens)i;
                    secondaryGreens.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }
                var tier = new Children();
                for (var i = 0; i < 6; i++)
                {
                    var value = (Tier)i;
                    tier.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }
                var rarity = new Children();
                for (var i = 0; i < 6; i++)
                {
                    var value = (Rarity)i;
                    rarity.Add(ColorSample.Create(color: value.ToString().ToLowerInvariant()));
                }

                return Container.Create(
                    name: "colors",
                    content: VStack.Create(
                        children: new Children
                        {
                            Row.Create(children: primaryBlues),
                            Row.Create(children: primaryBrowns),
                            Row.Create(children: primaryPurples),
                            Row.Create(children: secondaryReds),
                            Row.Create(children: secondaryYellows),
                            Row.Create(children: secondaryGreens),
                            Row.Create(children: tier),
                            Row.Create(children: rarity),
                        }));
            }

            private partial class ColorSample : RishElement<ColorSampleProps>
            {
                protected override Element Render() => Col.Create(
                    className: new ClassName
                    {
                        "color-sample",
                        "border-1",
                        $"border-{Props.color}",
                        "p-2"
                    },
                    children: VStack.Create(
                        children: new Children
                        {
                            H6.Create(
                                className: $"text-{Props.color}",
                                text: Props.color),
                            Square.Create(className: new ClassName
                            {
                                "color-square",
                                $"tint-{Props.color}"
                            }),
                            Div.Create(className: new ClassName
                            {
                                "color-square",
                                "themed",
                                $"bg-{Props.color}"
                            }),
                            HStack.Create(children: new Children
                            {
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--0"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--05"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--1"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--15"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--2"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--25"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--3"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--35"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--4"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--45"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--5"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--55"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--6"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--65"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--7"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--75"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--8"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--85"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--9"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--95"
                                }),
                                Div.Create(className: new ClassName
                                {
                                    "hcolor-square",
                                    "flex-grow-1",
                                    $"bg-{Props.color}--100"
                                })
                            })
                        }));
            }
            [RishValueType]
            public struct ColorSampleProps
            {
                public RishString color;
            }
        }
    }
}