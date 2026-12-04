using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TrackersContext : RishElement<TrackersContextProps>, IMountingListener
    {
        private Tracker.Content Tracker { get; set; }
        private Menu TrackerMenu { get; set; }

        private VisualElement _focusedElement;
        private VisualElement FocusedElement
        {
            set
            {
                if (_focusedElement == value)
                {
                    return;
                }

                _focusedElement?.UnregisterCallback<PointerUpEvent>(OnPointerUp);

                if (TrackerMenu == null || !TrackerMenu.ContainsInTree(value))
                {
                    _focusedElement = null;
                    return;
                }

                _focusedElement = value;
                _focusedElement?.RegisterCallback<PointerUpEvent>(OnPointerUp);
            }
        }

        private VisualElement Root { get; set; }

        void IMountingListener.ElementDidMount()
        {
            CameraController.Instance.OnShowMapChanged += Sappy.OnMap;
        }
        void IMountingListener.ElementWillUnmount()
        {
            CameraController.Instance.OnShowMapChanged -= Sappy.OnMap;

            Tracker = null;
            TrackerMenu = null;
            FocusedElement = null;

            Root?.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            Root = null;
        }

        public TrackersContext()
        {
            RegisterCallback<PointerDownEvent>(OnPointerDown, EventPhase.TrickleDown);
            RegisterCallback<PointerUpEvent>(OnPointerUp, EventPhase.TrickleDown);
            RegisterCallback<PointerCaptureEvent>(OnPointerCapture);
            RegisterCallback<PointerCaptureOutEvent>(OnPointerRelease);
            RegisterCallback<HideTrackerMenuEvent>(OnMenuClose);
        }

        protected override Element Render()
        {
            Element menu;
            VisualAttributes attributes;
            if (Tracker != null)
            {
                // TODO: Support transformed elements
                var localRect = WorldToLocal(Tracker.WorldContentRect);

                menu = Div.Create(
                    className: new ClassName {
                        "position-absolute",
                        "pointer-ignore"
                    },
                    style: new Style
                    {
                        left = localRect.xMin,
                        top = localRect.yMin,
                        right = localRect.xMax,
                        bottom = localRect.yMax,
                        width = localRect.width,
                        minWidth = localRect.width,
                        maxWidth = localRect.width,
                        height = localRect.height,
                        minHeight = localRect.height,
                        maxHeight = localRect.height,
                    },
                    children: Menu.Create(content: Tracker.Props.menu));

                attributes = Props.attributes + new Style
                {
                    pointerDetection = PointerDetectionMode.Rect
                };
            }
            else
            {
                menu = Element.Null;
                attributes = Props.attributes;
            }

            return Div.Create(
                attributes: attributes,
                children: new Children
                {
                    Props.children,
                    menu
                });
        }

        internal bool ShowMenu(Tracker.Content owner)
        {
            if (Tracker != null)
            {
                if (Tracker == owner)
                {
                    Dirty();
                }

                return false;
            }

            if (Root == null)
            {
                Root = GetFirstAncestorOfType<VisualElement>();
                while (Root?.parent != null)
                {
                    Root = Root.parent;
                }
            }
            Root?.RegisterCallback<KeyDownEvent>(OnKeyDown);

            Tracker = owner;

            Dirty();

            return true;
        }

        internal bool HideMenu(Tracker.Content owner)
        {
            if (owner != Tracker || owner == null)
            {
                return false;
            }

            Root?.UnregisterCallback<KeyDownEvent>(OnKeyDown);

            Tracker.Hidden();
            Tracker = null;
            Dirty();

            return true;
        }

        internal void RegisterMenu(Menu menu)
        {
            if (TrackerMenu != null)
            {
                throw new UnityException("Context is already showing a menu");
            }

            TrackerMenu = menu;
        }
        internal void UnregisterMenu(Menu menu)
        {
            if (TrackerMenu != menu)
            {
                throw new UnityException("Context is showing a different menu");
            }

            TrackerMenu = null;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape)
            {
                return;
            }

            HideMenu(Tracker);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (Tracker == null || TrackerMenu == null)
            {
                return;
            }

            var worldPosition = evt.position;

            // Ignore pointer events on tracker and menu
            if (Tracker.ContainsPoint(Tracker.WorldToLocal(worldPosition)) || Tracker.WorldContentRect.Contains(worldPosition))
            {
                return;
            }

            if (TrackerMenu.ContainsPoint(TrackerMenu.WorldToLocal(worldPosition)) || TrackerMenu.WorldContentRect.Contains(worldPosition))
            {
                return;
            }

            HideMenu(Tracker);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (Tracker == null || TrackerMenu == null)
            {
                return;
            }

            var worldPosition = evt.position;

            // Ignore pointer events on tracker
            if (Tracker.ContainsPoint(Tracker.WorldToLocal(worldPosition)) || Tracker.WorldContentRect.Contains(worldPosition))
            {
                return;
            }

            if (!TrackerMenu.ContainsPoint(TrackerMenu.WorldToLocal(worldPosition)) && !TrackerMenu.WorldContentRect.Contains(worldPosition))
            {
                return;
            }

            var target = evt.target;

            using var closeEvt = HideTrackerMenuEvent.GetPooled(target);
            target.SendEvent(closeEvt);
        }

        private void OnMenuClose(HideTrackerMenuEvent evt) => HideMenu(Tracker);

        private void OnPointerCapture(PointerCaptureEvent evt) => FocusedElement = evt.target as VisualElement;
        private void OnPointerRelease(PointerCaptureOutEvent evt) => FocusedElement = null;

        [SapTarget]
        private void OnMap(bool showingMap, bool transitioning)
        {
            if (!showingMap || transitioning)
            {
                HideMenu(Tracker);
            }
        }
    }

    [RishValueType]
    public struct TrackersContextProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
    }
}