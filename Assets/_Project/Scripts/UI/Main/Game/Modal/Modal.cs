using System;
using System.Collections.Generic;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Modal : RishElement<ModalProps, ModalState>, IMountingListener, IPropsListener<ModalProps>
    {
        public enum Size { XS, SM, MD, LG, XL, XXL, XXXL, XXXXL }

        private static SapStem<ulong> OnNewGUIDStem { get; } = new();
        private static SapTargets<ulong> OnNewGUID => OnNewGUIDStem.Targets;

        private static HashSet<ulong> TakenGUIDs { get; } = new();
        private static HashSet<ulong> TakenFailoverGUIDs { get; } = new();

        private CountdownId OffsetCountdown { get; set; }

        private WindowsContext _context;
        private WindowsContext Context
        {
            set
            {
                if (_context == value) return;

                _context?.OnFocus.Remove(Sappy.OnFocus);
                _context = value;
                value?.OnFocus.Add(Sappy.OnFocus);
            }
        }

        void IMountingListener.ElementDidMount()
        {
            Context = GetFirstAncestorOfType<WindowsContext>();
            UserPrefs.UIOpacity.ValueChanged += SappyState.SetOpacity;
            SetOpacity(UserPrefs.UIOpacity);
        }
        void IMountingListener.ElementWillUnmount()
        {
            Context = null;
            UserPrefs.UIOpacity.ValueChanged -= SappyState.SetOpacity;

            if (State.failoverGUID > 0)
            {
                OnNewGUID.Remove(Sappy.OnGUIDTaken);
            }
        }

        void IPropsListener<ModalProps>.PropsDidChange(ModalProps? prev)
        {
            if (Props.guid.HasValue)
            {
                var guid = Props.guid.Value;
                if (TakenGUIDs.Add(guid))
                {
                    OnNewGUIDStem.Send(guid);
                }
            }
            else if (State.failoverGUID == 0)
            {
                OnNewGUID.Add(Sappy.OnGUIDTaken);
                SetupFailoverGUID();
            }

            if (State.isEditingTitle && !Props.canEditTitle)
            {
                SetIsEditingTitle(false);
            }

            if (prev.HasValue && prev.Value.positioningKey.value == Props.positioningKey.value) return;

            Vector2 offset;
            if (GetOffsetPlayerPrefKey(Props.positioningKey, out var xPrefName, out var yPrefName))
            {
                if (PlayerPrefs.HasKey(xPrefName) && PlayerPrefs.HasKey(yPrefName))
                {
                    offset = new Vector2(PlayerPrefs.GetFloat(xPrefName), PlayerPrefs.GetFloat(yPrefName));
                }
                else
                {
                    offset = Props.defaultOffset;
                }
            }
            else
            {
                offset = Props.defaultOffset;
            }
            SetOffset(offset);
        }

        void IPropsListener<ModalProps>.PropsWillChange()
        {
            if (OffsetCountdown.IsActive(out var isActive) && isActive)
            {
                PersistOffset();
            }
            OffsetCountdown.Stop();
        }

        protected override Element Render()
        {
            var shadow = ModalShadow.Create(blur: 2, opacity: Opacity.V050);
            var square = Square.Create(radius: 3, className: new ClassName
            {
                "absolute-fill",
                "themed",
                "tint-paper",
                "pb-1"
            }, style: new Style
            {
                opacity = State.opacity
            });
            var tallHeader = !Props.subtitle.IsEmpty;
            var headerBackground = HeaderBackground.Create(
                modalSize: Props.size,
                tall: tallHeader,
                focused: State.focused);
            var header = Header.Create(
                disabled: Props.disabled,
                title: Props.title,
                subtitle: Props.subtitle,
                icon: Props.icon,
                editableTitle: Props.editableTitle,
                canEditTitle: Props.canEditTitle,
                editTitleAction: Sappy.StartRename,
                dropdownOptions: Props.dropdownOptions,
                onDropdown: SappyProps.OnDropdown,
                hyperlink: Props.hyperlink,
                hexTile: Props.hexTile);
            var content = VStack.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    headerBackground,
                    SelectorContext.Create(
                        className: new ClassName
                        {
                            "modal-content",
                            "p-4",
                            "themed",
                            "text-azure",
                        },
                        children: Props.content)
                });
            var rtl = RTLSquare.Create(
                details: 3,
                className: new ClassName
                {
                    "absolute-fill",
                    "m-1",
                    "themed",
                    Props.isFocusedInventory ? "tint-yellow--8" : "tint-wine--2",
                    "pointer-none"
                });
            Element overlay;
            if (State.isEditingTitle)
            {
                overlay = Overlay.Create(
                    className: "modal-overlay",
                    border: 4,
                    padding: 4,
                    content: RenameOverlay.Create(
                        title: Props.title,
                        renameAction: Sappy.Rename,
                        cancelAction: Sappy.EndRename));
            }
            else
            {
                var overlays = new Children();
                foreach (var v in Props.overlay)
                {
                    if (!v.IsValid) continue;
                    overlays.Add(Overlay.Create(
                        className: "modal-overlay",
                        border: v.border,
                        content: v.content,
                        minHeight: v.minHeight,
                        padding: v.padding ?? 4));
                }

                overlay = overlays.Count > 0 ? Div.Create(className: "absolute-fill", children: overlays) : Element.Null;
            }
            var closeBtn = Props.hideCloseButton ? Element.Null : CloseButton.Create(color: CloseButton.Color.Azure, action: SappyProps.CloseAction);

            return Window.Create(
                guid: Props.guid ?? State.failoverGUID,
                open: Props.open,
                draggable: Props.draggable ?? true,
                alwaysOnTop: Props.alwaysOnTop,
                content: Div.Create(
                    attributes: Props.attributes + new ClassName
                    {
                        "modal",
                        Props.size switch
                        {
                            Size.XS => "modal-xs",
                            Size.SM => "modal-sm",
                            Size.MD => "modal-md",
                            Size.LG => "modal-lg",
                            Size.XL => "modal-xl",
                            Size.XXL => "modal-xxl",
                            Size.XXXL => "modal-xxxl",
                            Size.XXXXL => "modal-xxxxl",
                            _ => throw new ArgumentException("Invalid size")
                        },
                        tallHeader ? "tall-header" : string.Empty,
                        "pointer-detection"
                    },
                    children: new Children
                    {
                        shadow,
                        square,
                        content,
                        rtl,
                        header,
                        overlay,
                        closeBtn
                    }),
                offset: State.offset,
                onDrag: Sappy.OnDrag);
        }

        [SapTarget]
        private void StartRename() => SetIsEditingTitle(true);
        [SapTarget]
        private void Rename(string title)
        {
            Props.onTitleEdited?.Invoke(title);
            EndRename();
        }

        [SapTarget]
        private void EndRename() => SetIsEditingTitle(false);

        [SapTarget]
        private void OnFocus(ulong guid)
        {
            if (guid == (Props.guid ?? State.failoverGUID))
            {
                SetFocused(true);
                Props.onFocus?.Invoke();
                return;
            }

            SetFocused(false);
        }

        [SapTarget]
        private void OnGUIDTaken(ulong guid)
        {
            if (State.failoverGUID != guid) return;

            SetupFailoverGUID();
        }
        private void SetupFailoverGUID()
        {
            for (ulong i = 1, n = ulong.MaxValue; i < n; i++)
            {
                if (TakenGUIDs.Contains(i) || TakenFailoverGUIDs.Contains(i)) continue;

                SetFailoverGUID(i);
                TakenFailoverGUIDs.Add(i);
                break;
            }
        }

        [SapTarget]
        private void OnDrag(WindowDragData data) => SetOffset(State.offset + data.delta, !data.isInitialization);

        private void SetOffset(Vector2 v, bool persist)
        {
            SetOffset(v);

            OffsetCountdown.Stop();
            if (persist)
            {
                OffsetCountdown = DoMotion.Countdown(2, Sappy.PersistOffset);
            }
        }

        [SapTarget]
        private void PersistOffset()
        {
            if (!GetOffsetPlayerPrefKey(Props.positioningKey, out var xPrefName, out var yPrefName)) return;

            PlayerPrefs.SetFloat(xPrefName, State.offset.x);
            PlayerPrefs.SetFloat(yPrefName, State.offset.y);
            PlayerPrefs.Save();
        }

        private static bool GetOffsetPlayerPrefKey(string key, out string xPrefName, out string yPrefName)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                xPrefName = null;
                yPrefName = null;
                return false;
            }

            var prefName = $"WindowOffset{{0}}|~{key}";
            xPrefName = $"{{0}}X|~{prefName}";
            yPrefName = $"{{0}}Y|~{prefName}";

            return true;
        }

    }

    [RishValueType]
    public struct ModalOverlay
    {
        public RTLDetails border;
        public Element content;
        public int minHeight;
        public Spacer? padding;

        public bool IsValid => content.IsValid;

        public ModalOverlay(Element content) : this(default, content) { }
        public ModalOverlay(RTLDetails border, Element content) : this(border, content, 0) { }

        public ModalOverlay(RTLDetails border, Element content, int minHeight)
        {
            this.border = border;
            this.content = content;
            this.minHeight = minHeight;
            padding = null;
        }

        public static implicit operator ModalOverlay((RTLDetails border, Element content, int minHeight) overlay) => new(overlay.border, overlay.content, overlay.minHeight);
        public static implicit operator ModalOverlay((RTLDetails border, Element content) overlay) => new(overlay.border, overlay.content, 0);
        public static implicit operator ModalOverlay(Element content) => new(default, content, 0);
    }

    [RishValueType]
    public struct ModalProps
    {
        [Expand]
        public VisualAttributes attributes;

        public ulong? guid;

        public bool disabled;
        public Modal.Size size;
        public bool open;

        public RishString title;
        public RishString subtitle;
        public RishString icon;

        public Element content;

        public RishList<ModalOverlay> overlay;

        public bool editableTitle;
        public bool canEditTitle;
        public int? titleMaxLength;
        public RishList<DropdownOption> dropdownOptions;
        public RishString hyperlink;
        public LargeHexTile? hexTile;

        public Vector2 defaultOffset;

        public bool? draggable;
        public bool hideCloseButton;
        public bool alwaysOnTop;

        public RishString positioningKey;
        public bool isFocusedInventory;

        public Action closeAction;
        public Action onFocus;
        public Action<string> onTitleEdited;
        public Action<int> onDropdown;
    }

    [RishValueType]
    public struct ModalState
    {
        public ulong failoverGUID;
        public bool focused;
        public bool isEditingTitle;
        public float opacity;

        public Vector2 offset;
    }
}