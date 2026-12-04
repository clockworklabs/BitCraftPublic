using System;
using System.Linq;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmblemEditorModal
    {
        private partial class SecondaryColorScreen : RishElement<SecondaryColorScreenProps, SecondaryColorScreenState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetupOptions();
            }
            void IPropsListener.PropsWillChange() { }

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

                    foreach (var empireColorDesc in SpacetimeService.conn.Db.EmpireColorDesc.Iter()
                                 .Where(x => x.Color2Argb.HasValue)
                                 .Select(x => (x.Id, x.ColorArgb.ToColorARGB()))
                                 .OrderBy(x =>
                                 {
                                     Color.RGBToHSV(x.Item2, out var h, out _, out _);
                                     return h;
                                 }))
                    {
                        options.Add(Option.Create(
                            id: empireColorDesc.Id,
                            iconAddress: BasicIcons.Hexagon,
                            iconColor: empireColorDesc.Item2,
                            selected: empireColorDesc.Id == Props.empireColorId,
                            selectedAction: OnOptionSelected));
                    }

                    SetOptions(options);
                }
            }

            private void OnOptionSelected(int id) => Props.selectedAction?.Invoke(id);
        }

        [RishValueType]
        public struct SecondaryColorScreenProps
        {
            public int empireColorId;

            [IgnoreComparison]
            public Action<int> selectedAction;
        }

        [RishValueType]
        public struct SecondaryColorScreenState
        {
            public Children options;
        }
    }
}