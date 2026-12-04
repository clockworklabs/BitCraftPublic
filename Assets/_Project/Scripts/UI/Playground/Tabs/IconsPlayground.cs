using System;
using System.Linq;
using System.Reflection;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab IconsTab => new Tab { title = "Icons", modalContent = IconsPlayground.Create() };

        public partial class IconsPlayground : RishElement<NoProps, IconsPlaygroundState>
        {
            protected override Element Render()
            {
                var filter = !State.search.IsEmpty;
                var lowercaseSearch = filter ? State.search.ToLowerInvariant() : null;

                var basicIcons = new Children();
                foreach (var icon in GetIcons(typeof(BasicIcons)))
                {
                    var value = icon.value;
                    var c = value[0];
                    var unicode = $"U+{(int)c:x4}".ToUpperInvariant();

                    if (filter && !icon.name.Contains(lowercaseSearch, StringComparison.OrdinalIgnoreCase) && !unicode.Contains(lowercaseSearch, StringComparison.OrdinalIgnoreCase)) continue;

                    basicIcons.Add(HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    H3.Create(text: icon.name),
                                    H6.Create(text: $"({unicode})")
                                }),
                            Icon.Create(size: 6, symbol: value),
                            Icon.Create(size: 6, symbol: value, showOutline: true, outlineClassName: "text-white"),
                            Icon.Create(size: 6, symbol: value, showOutline: true, outlineClassName: "text-white", showThickOutline: true, thickOutlineClassName: "text-azure")
                        }));
                }

                var simplifiedIcons = new Children();
                foreach (var icon in GetIcons(typeof(SimplifiedIcons)))
                {
                    var value = icon.value;
                    var c = value[0];
                    var unicode = $"U+{(int)c:x4}".ToUpperInvariant();

                    if (filter && !icon.name.Contains(lowercaseSearch, StringComparison.OrdinalIgnoreCase) && !unicode.Contains(lowercaseSearch, StringComparison.OrdinalIgnoreCase)) continue;

                    simplifiedIcons.Add(HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    H3.Create(text: icon.name),
                                    H6.Create(text: $"({unicode})")
                                }),
                            Icon.Create(size: 6, symbol: value),
                            Icon.Create(size: 6, symbol: value, showOutline: true, outlineClassName: "text-white"),
                            Icon.Create(size: 6, symbol: value, showOutline: true, outlineClassName: "text-white", showThickOutline: true, thickOutlineClassName: "text-azure")
                        }));
                }

                var empireIcons = new Children();
                foreach (var icon in GetIcons(typeof(EmpireIcons)))
                {
                    var value = icon.value;
                    var c = value[0];
                    var unicode = $"U+{(int)c:x4}".ToUpperInvariant();

                    if (filter && !icon.name.Contains(lowercaseSearch, StringComparison.OrdinalIgnoreCase) && !unicode.Contains(lowercaseSearch, StringComparison.OrdinalIgnoreCase)) continue;

                    empireIcons.Add(HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            VStack.Create(
                                gap: 1,
                                children: new Children
                                {
                                    H3.Create(text: icon.name),
                                    HStack.Create(
                                        gap: 3,
                                        children: new Children
                                        {
                                            H6.Create(text: $"({unicode})"),
                                            c.IsBasicIcon()
                                                ? P.Create(text: "(Also a Basic Icon)")
                                                : c.IsSimplifiedIcon()
                                                    ? P.Create(text: "(Also a Simplified Icon)")
                                                    : Element.Null
                                        }),
                                }),
                            Icon.Create(size: 6, symbol: value),
                            Icon.Create(size: 6, symbol: value, showOutline: true, outlineClassName: "text-white"),
                            Icon.Create(size: 6, symbol: value, showOutline: true, outlineClassName: "text-white", showThickOutline: true, thickOutlineClassName: "text-azure")
                        }));
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 2,
                    children: new Children
                    {
                        SearchBar.Create(value: State.search, onChange: Sappy.SetSearch),
                        HStack.Create(
                            gap: 3,
                            className: "flex-grow-1",
                            children: new Children
                            {
                                VStack.Create(
                                    gap: 4,
                                    className: "flex-grow-1",
                                    children: new Children
                                    {
                                        H1.Create(text: "Basic"),
                                        VScrollView.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1",
                                                "py-2"
                                            },
                                            gap: 3,
                                            elementsSize: 99,
                                            children: basicIcons)
                                    }),
                                VStack.Create(
                                    gap: 4,
                                    className: "flex-grow-1",
                                    children: new Children
                                    {
                                        H1.Create(text: "Simplified"),
                                        VScrollView.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1",
                                                "py-2"
                                            },
                                            gap: 3,
                                            elementsSize: 99,
                                            children: simplifiedIcons)
                                    }),
                                VStack.Create(
                                    gap: 4,
                                    className: "flex-grow-1",
                                    children: new Children
                                    {
                                        H1.Create(text: "Empire"),
                                        VScrollView.Create(
                                            className: new ClassName
                                            {
                                                "flex-grow-1",
                                                "py-2"
                                            },
                                            gap: 3,
                                            elementsSize: 99,
                                            children: empireIcons)
                                    })
                            })
                    });
            }

            private static (string name, string value)[] GetIcons(Type iconsType) => iconsType.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                    .Where(fi =>
                    {
                        if (!fi.IsLiteral || fi.IsInitOnly) return false;
                        var value = fi.GetValue(null);
                        if (value == null) return false;
                        var stringValue = (string)value;
                        return !string.IsNullOrWhiteSpace(stringValue);
                    })
                    .Select(f => (f.Name, (string)f.GetValue(null)))
                    .ToArray();

            [SapTarget]
            private void SetSearch(string v) => SetSearch((RishString)v);
        }

        [RishValueType]
        public struct IconsPlaygroundState
        {
            public RishString search;
        }
    }
}