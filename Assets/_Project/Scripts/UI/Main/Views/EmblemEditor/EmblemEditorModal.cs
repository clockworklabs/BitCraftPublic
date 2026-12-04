using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmblemEditorModal : RishElement<EmblemEditorModalProps, EmblemEditorModalState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            if (!Global.EmpireEmblemState.TryGet(Props.empireEntityId, out var empireState))
            {
                return;
            }

            SetIconId(empireState.IconId);
            SetShapeId(empireState.ShapeId);
            SetPrimaryColorId(empireState.Color1Id);
            SetSecondaryColorId(empireState.Color2Id);
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (Props.empireEntityId == 0)
            {
                return Element.Null;
            }

            var tabs = new RishList<SmallTab>();
            for (var i = 0;
                 i < (int)Tab.Count;
                 i++)
            {
                var tab = (Tab)i;
                tabs.Add(new SmallTab
                {
                    title = tab.GetTitle(),
                    content = tab switch
                    {
                        Tab.Icon => IconScreen.Create(empireIconId: State.iconId, selectedAction: SetIconId),
                        Tab.Shape => ShapeScreen.Create(empireIconId: State.shapeId, selectedAction: SetShapeId),
                        Tab.Color1 => PrimaryColorScreen.Create(empireColorId: State.primaryColorId, selectedAction: SetPrimaryColorId),
                        Tab.Color2 => SecondaryColorScreen.Create(empireColorId: State.secondaryColorId, selectedAction: SetSecondaryColorId),
                        _ => throw new ArgumentOutOfRangeException()
                    }
                });
            }

            return UniqueModal.Create(
                type: ModalType.EmblemEditor,
                size: Modal.Size.XL,
                content: VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        Preview.Create(
                            iconId: State.iconId,
                            shapeId: State.shapeId,
                            primaryColorId: State.primaryColorId,
                            secondaryColorId: State.secondaryColorId),
                        SmallTabsAutoNavigator.Create(
                            tabs: tabs),
                        VStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                SmallButton.Create(
                                    type: SmallButton.Type.Secondary,
                                    label: "Randomize",
                                    action: OnRandomizeButtonClicked),
                                HStack.Create(
                                    gap: 1,
                                    children: new Children
                                    {
                                        SmallButton.Create(
                                            className: "flex-basis-50",
                                            label: "Apply",
                                            action: OnApplyButtonClicked),
                                        SmallButton.Create(
                                            className: "flex-basis-50",
                                            type: SmallButton.Type.Secondary,
                                            label: "Cancel",
                                            action: Close),
                                    })
                            })
                    }));
        }

        private void OnRandomizeButtonClicked()
        {
            var icons = SpacetimeService.conn.Db.EmpireIconDesc.Iter().Where(x => !x.IsShape).ToArray();
            var shapes = SpacetimeService.conn.Db.EmpireIconDesc.Iter().Where(x => x.IsShape).ToArray();
            var primaryColors = SpacetimeService.conn.Db.EmpireColorDesc.Iter().Where(x => x.Color2Argb == null).ToArray();
            var secondaryColors = SpacetimeService.conn.Db.EmpireColorDesc.Iter().Where(x => x.Color2Argb != null).ToArray();
            var iconId = icons.ElementAtOrDefault(UnityEngine.Random.Range(0, icons.Length))?.Id ?? 0;
            var shapeId = shapes.ElementAtOrDefault(UnityEngine.Random.Range(0, shapes.Length))?.Id ?? 0;
            var color1Id = primaryColors.ElementAtOrDefault(UnityEngine.Random.Range(0, primaryColors.Length))?.Id ?? 0;
            var color2Id = secondaryColors.ElementAtOrDefault(UnityEngine.Random.Range(0, secondaryColors.Length))?.Id ?? 0;

            SetIconId(iconId);
            SetShapeId(shapeId);
            SetPrimaryColorId(color1Id);
            SetSecondaryColorId(color2Id);
        }

        private void OnApplyButtonClicked()
        {
            RequestManager.Shared.EmpireChangeEmblem(Props.empireEntityId, State.iconId, State.shapeId, State.primaryColorId, State.secondaryColorId);
            Close();
        }

        private static void Close() => UIState.Close(ModalType.EmblemEditor);
    }

    [RishValueType]
    public struct EmblemEditorModalProps
    {
        public ulong empireEntityId;
    }

    [RishValueType]
    public struct EmblemEditorModalState
    {
        public int iconId;
        public int shapeId;
        public int primaryColorId;
        public int secondaryColorId;
    }
}