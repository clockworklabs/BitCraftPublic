using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace BitCraft.UI.Randy
{
    public partial class Label : RishElement<LabelProps, LabelState>, IMountingListener
    {
        private HyperlinkTooltipsContext _tooltipsContext;
        private HyperlinkTooltipsContext TooltipsContext => _tooltipsContext ??= GetFirstAncestorOfType<HyperlinkTooltipsContext>();

        private Vector2? _rootSize;
        private Vector2 RootSize
        {
            get
            {
                if (!_rootSize.HasValue)
                {
                    var root = GetFirstAncestorOfType<VisualElement>();
                    while (root.parent != null)
                    {
                        root = root.parent;
                    }

                    _rootSize = root.contentRect.size;
                }

                return _rootSize.Value;
            }
        }

        private static int _pointerOverLinkTagCount;
        private static int PointerOverLinkTagCount
        {
            get => _pointerOverLinkTagCount;
            set
            {
                if (_pointerOverLinkTagCount == value) return;
                _pointerOverLinkTagCount = value;

                if (value > 0)
                {
                    DynamicCursor.Set(CursorType.InspectEntity);
                }
                else
                {
                    DynamicCursor.Set(CursorType.Normal);
                }
            }
        }

        private LookAt _lookAt;
        private LookAt LookAt
        {
            get => _lookAt;
            set
            {
                _lookAt?.OnLookAt.Remove(SappyState.SetLookAtData);
                _lookAt = value;
                if (value != null)
                {
                    value.OnLookAt.Add(SappyState.SetLookAtData);
                    SetLookAtData(value.GetData());
                }
            }
        }

        public Label()
        {
            RegisterCallback<PointerDownLinkTagEvent>(OnPointerDownLinkTag);
            RegisterCallback<PointerOverLinkTagEvent>(OnPointerOverLinkTag);
            RegisterCallback<PointerOutLinkTagEvent>(OnPointerOutLinkTag);
            RegisterCallback<PointerMoveLinkTagEvent>(OnPointerMoveLinkTag);
        }

        void IMountingListener.ElementDidMount()
        {
            LookAt = GetFirstAncestorOfType<LookAt>();
        }
        void IMountingListener.ElementWillUnmount()
        {
            LookAt = null;

            OnPointerOutLinkTag(null);

            _tooltipsContext = null;
            _rootSize = null;
        }

        protected override Element Render()
        {
            Element content;
            if (LookAt == null)
            {
                content = RishUI.Elements.Label.Create(
                    attributes: Props.attributes,
                    text: Props.text.value.Replace(Internationalization.I18N.NO_LOCALIZATION_MARKER, "", System.StringComparison.OrdinalIgnoreCase),
                    enableRichText: true,
                    parseEscapeSequences: Props.parseEscapeSequences,
                    onElided: SappyState.SetIsElided);
            }
            else
            {
                content = PerspectiveLabel.Create(
                    attributes: Props.attributes,
                    text: Props.text,
                    enableRichText: true,
                    parseEscapeSequences: Props.parseEscapeSequences,
                    onElided: SappyState.SetIsElided,
                    angles: State.lookAtData.eulerAngles,
                    pivot: State.lookAtData.pivot,
                    zPosition: Props.zPosition);
            }

            return Props.displayTooltipWhenElided && !Props.tooltip.IsEmpty
                ? SimpleTooltip.Create(
                    text: State.isElided ? Props.tooltip : null,
                    content: content)
                : content;
        }

        private void OnPointerDownLinkTag(PointerDownLinkTagEvent evt)
        {
            bool managed;
            switch (evt.button)
            {
                case 0:
                    managed = Hyperlinks.ActOnLinkId(evt.linkID);
                    break;
                case 1:
                    var screenPosition = evt.position / RootSize * new Vector2(Screen.width, Screen.height);
                    managed = Hyperlinks.ContextMenuLinkId(evt.linkID, screenPosition);
                    break;
                default:
                    return;
            }

            if (managed)
            {
                evt.StopPropagation();
            }
        }

        private void OnPointerOverLinkTag(PointerOverLinkTagEvent evt)
        {
            if (State.tooltipId > 0 || !Hyperlinks.ParseLinkId(evt.linkID, out var type, out var value)) return;

            using (ManagedContext.New())
            {
                if (Hyperlinks.GetInfoOnLinkId(type, value, out var info))
                {
                    SetTooltipId(TooltipsContext?.Show(info, evt.position) ?? 0);
                    SetTooltip(info);
                }
            }
        }
        private void OnPointerOutLinkTag(PointerOutLinkTagEvent evt)
        {
            if (State.tooltipId <= 0) return;

            TooltipsContext?.Hide(State.tooltipId);

            SetTooltipId(0);
            SetTooltip(Element.Null);
        }

        private void OnPointerMoveLinkTag(PointerMoveLinkTagEvent evt)
        {
            if (State.tooltipId <= 0) return;

            TooltipsContext?.Show(State.tooltipId, State.tooltip, evt.position);
        }

        private void SetTooltipId(ulong value)
        {
            if (value > 0 && State.tooltipId <= 0)
            {
                PointerOverLinkTagCount++;
            }
            else if (value <= 0 && State.tooltipId > 0)
            {
                PointerOverLinkTagCount--;
            }

            RishSetTooltipId(value);
        }
    }

    [RishValueType]
    public struct LabelProps
    {
        [Expand]
        public VisualAttributes attributes;
        public RishString text;
        public RishString tooltip;
        public bool parseEscapeSequences;
        public bool displayTooltipWhenElided;

        public float zPosition;
    }

    [RishValueType]
    public struct LabelState
    {
        public bool isElided;
        public ulong tooltipId;
        public Element tooltip;

        public LookAtData lookAtData;
    }
}