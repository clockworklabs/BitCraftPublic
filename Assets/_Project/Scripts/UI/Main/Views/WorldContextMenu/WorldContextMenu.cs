using System;
using System.Collections.Generic;
using Roots;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class WorldContextMenu : RishElement<NoProps, WorldContextMenuState>, IMountingListener, IContextual
    {
        Element IContextual.Menu => State.menu;
        ContextualAnchor IContextual.MenuAnchor => ContextualAnchor.TopLeft;
        bool IContextual.MenuAnchorCanChange => true;

        public static WorldContextMenu Shared;

        private ContextualContext Context { get; set; }

        public bool IsShowingMenu => State.isShowingMenu;

        void IMountingListener.ElementDidMount()
        {
            Shared = this;
            Context = GetFirstAncestorOfType<ContextualContext>();

            UIState.OnWorldContextMenu += ShowContextMenu;
            UIState.OnTogglableUIStateChanged += OnUIToggle;
        }

        void IMountingListener.ElementWillUnmount()
        {
            Shared = null;
            Context?.HideContextMenu(this);

            UIState.OnWorldContextMenu -= ShowContextMenu;
            UIState.OnTogglableUIStateChanged -= OnUIToggle;
        }

        protected override Element Render() => Element.Null;

        private void ShowContextMenu(Vector3 screenPosition, List<ContextualEntry> entries, Action onClose)
        {
            using (ManagedContext.New())
            {
                SetMenu(InternalMenu.Create(entries: entries, onClose: OnCloseInternal));
            }

            var multiplier = ParentWorldContentRect.height / Screen.height;
            Context.ShowContextMenu(this, screenPosition * multiplier);

            void OnCloseInternal()
            {
                onClose?.Invoke();
                SetMenu(Element.Null);
            }
        }

        public void HideContextMenu()
        {
            Context.HideContextMenu(this);
            SetMenu(Element.Null);
        }

        private void OnUIToggle()
        {
            if (!CameraController.Instance.ShowingMap)
            {
                return;
            }

            Context.HideContextMenu(this);
        }

        private partial class InternalMenu : RishElement<InternalMenuProps>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                PopupEvents.RaiseOpenEvent(PopupType.WorldContextMenu);
            }

            void IMountingListener.ElementWillUnmount()
            {
                PopupEvents.RaiseCloseEvent(PopupType.WorldContextMenu);
                Props.onClose?.Invoke();
            }

            protected override Element Render() => SimpleContextual.SimpleContextMenu.Create(entries: Props.entries);
        }

        [RishValueType]
        public struct InternalMenuProps
        {
            public RishList<ContextualEntry> entries;
            [IgnoreComparison]
            public Action onClose;
        }
    }

    [RishValueType]
    public struct WorldContextMenuState
    {
        public Element menu;

        public bool isShowingMenu => menu.IsValid;
    }
}