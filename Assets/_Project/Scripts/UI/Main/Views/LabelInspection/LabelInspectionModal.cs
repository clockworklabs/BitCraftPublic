using RishUI;
using Sappy;
#if !UNITY_EDITOR
using System.Linq;
#endif

namespace BitCraft.UI.Randy
{
    public partial class LabelInspectionModal : RishElement<NoProps, LabelInspectionModalState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            HierarchicalLabel.OnInspection.Add(Sappy.SetText);
#if UNITY_EDITOR
            SetIsTranslator(true);
#else
            SpacetimeService.global.Db.OfficialTranslators.OnInsert += OfficialTranslators_OnInsert;
            SpacetimeService.global.Db.OfficialTranslators.OnDelete += OfficialTranslators_OnDelete;

            Setup(SpacetimeService.global.Db.OfficialTranslators.PlayerEntityId.Filter(Player.LocalEntityId).FirstOrDefault());
#endif
        }
        void IMountingListener.ElementWillUnmount()
        {
            HierarchicalLabel.OnInspection.Remove(Sappy.SetText);
#if !UNITY_EDITOR
            SpacetimeService.global.Db.OfficialTranslators.OnInsert -= OfficialTranslators_OnInsert;
            SpacetimeService.global.Db.OfficialTranslators.OnDelete -= OfficialTranslators_OnDelete;
#endif
        }

        protected override Element Render() => State.isTranslator
            ? Modal.Create(
                guid: (ulong)ModalType.LabelInspectionModal,
                title: "Label Inspection",
                size: Modal.Size.LG,
                open: !State.text.IsEmpty,
                closeAction: Sappy.Close,
                content: Content.Create(text: State.text, languageHashCode: State.translatorLanguageHashCode))
            : Element.Null;

        [SapTarget]
        private void SetText(string value) => SetText((RishString)value);

        [SapTarget]
        private void Close() => SetText((string)null);

#if !UNITY_EDITOR
        private void OfficialTranslators_OnInsert(Global.EventContext context, Global.OfficialTranslators row)
        {
            if (row.PlayerEntityId != Player.LocalEntityId) return;
            Setup(row);
        }
        private void OfficialTranslators_OnDelete(Global.EventContext context, Global.OfficialTranslators row)
        {
            if (row.PlayerEntityId != Player.LocalEntityId) return;
            Setup(null);
        }
#endif

        private void Setup(Global.OfficialTranslators state)
        {
            if (state != null)
            {
                SetIsTranslator(true);
                SetTranslatorLanguageHashCode(state.Lang.GetHashCode());
            }
            else
            {
                SetIsTranslator(false);
                SetTranslatorLanguageHashCode(null);
            }
        }

        private void SetIsTranslator(bool value)
        {
            RishSetIsTranslator(value);
            if (value)
            {
                LabelInspection.Activate();
            }
            else
            {
                LabelInspection.Deactivate();
            }
        }
    }

    [RishValueType]
    public struct LabelInspectionModalState
    {
        public bool isTranslator;
        public int? translatorLanguageHashCode;
        public RishString text;

    }
}