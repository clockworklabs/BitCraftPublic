using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class EmblemEditorModal
    {
        private partial class ShapeScreen : RishElement<ShapeScreenProps, ShapeScreenState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetupOptions();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => GridScrollView.Create(
                className: new ClassName
                {
                    "emblem-editor-tab",
                    "my-3"
                },
                children: State.options,
                elementsPerRow: 8,
                gap: 1);

            private void SetupOptions()
            {
                using (ManagedContext.New())
                {
                    var options = new Children();

                    foreach (var empireColorDesc in SpacetimeService.conn.Db.EmpireIconDesc.Iter()
                                 .Where(x => x.IsShape))
                    {
                        options.Add(Option.Create(
                            id: empireColorDesc.Id,
                            iconAddress: empireColorDesc.IconUnicode,
                            selected: empireColorDesc.Id == Props.empireIconId,
                            selectedAction: OnOptionSelected));
                    }

                    SetOptions(options);
                }
            }

            private void OnOptionSelected(int id) => Props.selectedAction?.Invoke(id);
        }

        [RishValueType]
        public struct ShapeScreenProps
        {
            public int empireIconId;

            [IgnoreComparison]
            public Action<int> selectedAction;
        }

        [RishValueType]
        public struct ShapeScreenState
        {
            public Children options;
        }
    }
}