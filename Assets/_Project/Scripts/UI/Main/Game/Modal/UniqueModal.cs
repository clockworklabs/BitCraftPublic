using System;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{

    public partial class UniqueModal : RishElement<UniqueModalProps, UniqueModalState>, IMountingListener, IPropsListener<UniqueModalProps>
    {
        void IMountingListener.ElementDidMount()
        {
            UIState.OnModalsStateChanged += SetupOpen;
            CameraController.Instance.OnMap += SetShowingMap;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnModalsStateChanged -= SetupOpen;
            CameraController.Instance.OnMap -= SetShowingMap;
        }

        void IPropsListener<UniqueModalProps>.PropsDidChange(UniqueModalProps? prev)
        {
            Props.type.RegisterOnboardingListener(SetAsAvailable);

            if (prev.HasValue && prev.Value.type == Props.type) return;

            SetupOpen();
        }
        void IPropsListener<UniqueModalProps>.PropsWillChange()
        {
            Props.type.UnregisterOnboardingListener(SetAsAvailable);
        }

        protected override Element Render()
        {
            var title = Props.title.IsEmpty ? Props.type.GetTitle() : (string)Props.title;
            var icon = Props.icon.IsEmpty ? Props.type.GetIcon() : (string)Props.icon;

            return Modal.Create(
                name: title.ToLower().Replace(' ', '-'),
                className: Props.className,
                guid: (ulong)Props.type,
                size: Props.size,
                open: State.available && State.open && (Props.type.AvailableInMap() || !State.showingMap),
                title: title,
                subtitle: Props.subtitle,
                icon: icon,
                positioningKey: $"Unique{(int)Props.type}",
                isFocusedInventory: Props.isFocusedInventory,
                content: Props.content,
                overlay: Props.overlay,
                draggable: Props.draggable,
                hideCloseButton: Props.hideCloseButton,
                alwaysOnTop: Props.alwaysOnTop,
                editableTitle: Props.editableTitle,
                canEditTitle: Props.canEditTitle,
                titleMaxLength: Props.titleMaxLength,
                onFocus: Sappy.OnModalFocus,
                onTitleEdited: Sappy.OnTitleChange,
                closeAction: Sappy.Close,
                dropdownOptions: Props.dropdownOptions,
                onDropdown: SappyProps.OnDropdown,
                hyperlink: Props.hyperlink,
                hexTile: Props.hexTile);
        }

        private void SetAsAvailable() => SetAvailable(true);

        private void SetupOpen() => SetOpen(UIState.IsOpen(Props.type));

        [SapTarget]
        private void OnModalFocus() => Props.onFocus?.Invoke();
        [SapTarget]
        private void OnTitleChange(string v) => Props.onTitleEdited?.Invoke(v);
        [SapTarget]
        private void Close() => UIState.Close(Props.type);
    }

    [RishValueType]
    public struct UniqueModalProps
    {
        public ClassName className;

        public ModalType type;
        public Modal.Size size;
        public RishString subtitle;
        public Element content;
        public RishList<ModalOverlay> overlay;
        public RishString title;
        public RishString icon;
        public bool isFocusedInventory;
        public bool canEditTitle;
        public bool editableTitle;
        public int? titleMaxLength;
        public RishList<DropdownOption> dropdownOptions;
        public RishString hyperlink;
        public LargeHexTile? hexTile;

        public bool? draggable;
        public bool hideCloseButton;
        public bool alwaysOnTop;

        public Action onFocus;
        public Action<string> onTitleEdited;
        public Action<int> onDropdown;
    }

    [RishValueType]
    public struct UniqueModalState
    {
        public bool available;
        public bool open;
        public bool showingMap;

        [Default]
        private static UniqueModalState Default => new() { showingMap = CameraController.Instance.ShowingMap };
    }
}