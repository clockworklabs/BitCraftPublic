using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceBuyTab
    {
        public class Tag
        {
            public string Name { get; }
            public Tag Parent { get; }
            private List<Tag> Children { get; set; }
            private ReadOnlyCollection<Tag> _readOnlyChildren;
            public ReadOnlyCollection<Tag> AllChildren => _readOnlyChildren ??= Children?.AsReadOnly();

            public string WholeTag => string.IsNullOrWhiteSpace(Parent?.WholeTag) ? Name : $"{{0}}/{{1}}|~{Parent.WholeTag}|~{Name}";

            public static Tag TopLevel { get; }

            static Tag()
            {
                TopLevel = new Tag(null, null);

                foreach (var item in ItemDesc.Enumerator.Where(x => x.CompendiumEntry))
                {
                    if (!item.CompendiumEntry) continue;
                    TopLevel.Add(item.Tag);
                }
                foreach (var cargo in CargoDesc.Enumerator)
                {
                    TopLevel.Add(cargo.Tag);
                }

                TopLevel.SortChildren();
            }

            public Tag(string name, Tag parent)
            {
                Name = name;
                Parent = parent;
                if (parent == null) return;
                var parentChildren = parent.Children;
                if (parentChildren == null)
                {
                    parentChildren = new List<Tag>();
                    parent.Children = parentChildren;
                }
                parentChildren.Add(this);
            }

            private void Add(string tag)
            {
                if (string.IsNullOrWhiteSpace(tag)) return;

                var slashIndex = tag.IndexOf('/');
                var immediateChild = slashIndex < 0 ? tag : tag[..slashIndex];
                if (string.IsNullOrWhiteSpace(immediateChild)) return;

                var child = Get(immediateChild);
                if (child == null)
                {
                    child = new Tag(immediateChild, this);
                }

                if (slashIndex < 0) return;

                child.Add(tag[(slashIndex + 1)..]);
            }

            private void SortChildren()
            {
                if (Children == null || Children.Count <= 0) return;

                Children.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));

                foreach (var child in Children)
                {
                    child.SortChildren();
                }
            }

            public Tag Get(string tag)
            {
                if (string.IsNullOrWhiteSpace(tag)) return null;

                var slashIndex = tag.IndexOf('/');
                var immediateChild = slashIndex < 0 ? tag : tag[..slashIndex];
                if (string.IsNullOrWhiteSpace(immediateChild)) return null;

                var child = Children?.Find(child => child.Name.Equals(immediateChild, StringComparison.OrdinalIgnoreCase));
                if (child == null) return null;
                if (slashIndex < 0)
                {
                    return child;
                }
                return child.Get(tag[(slashIndex + 1)..]);
            }

            public override string ToString() => BuildTreeString(0, "", new StringBuilder());

            private string BuildTreeString(int level, string indentation, StringBuilder stringBuilder)
            {
                if (stringBuilder == null) return null;

                int childrenLevel;
                string childrenIndentation;
                if (Parent == null)
                {
                    childrenLevel = level;
                    childrenIndentation = indentation;
                }
                else
                {
                    stringBuilder.AppendLine($"{{0}}{{1}}: {{2}}|~{indentation}|~{level}|~{Name}");
                    childrenLevel = level + 1;
                    childrenIndentation = $"{{0}}    |~{indentation}";
                }

                if (Children != null)
                {
                    foreach (var child in Children)
                    {
                        child.BuildTreeString(childrenLevel, childrenIndentation, stringBuilder);
                    }
                }

                return stringBuilder.ToString();
            }
        }

        public partial class CategoriesFilter : RishElement<CategoriesFilterProps, CategoriesFilterState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetLayer(Props.tag.IsEmpty ? 0 : Props.tag.value.Count(c => c == '/') + 1);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                gap: 1,
                children: new Children
                {
                    H5.Create(
                        className: new ClassName
                        {
                            "py-2",
                            "alpha-50",
                            "text-center",
                            "themed",
                            "text-sand"
                        },
                        text: "Categories"),
                    SimpleContainer.Create(
                        className: new ClassName
                        {
                            "marketplace-buy-categories",
                            "flex-grow-1",
                            "p-3"
                        },
                        content: StackedDiv.Create(
                            className: "flex-grow-1",
                            layer: State.layer,
                            actAsCarousel: true,
                            children: CategoriesFilterLevel.Create(tag: Props.tag, /*showUnavailable: Props.showUnavailable,*/ onNavigation: Sappy.OnNavigation)))
                });

            [SapTarget]
            private void OnNavigation(RishString value) => OnTagFilter(value);
        }

        [RishValueType]
        public struct CategoriesFilterProps
        {
            // public bool showUnavailable; // TODO
            public RishString tag;

            public Action<string> onTagFilter;
        }

        [RishValueType]
        public struct CategoriesFilterState
        {
            public int layer;
        }
    }
}