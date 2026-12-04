using System;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using Sappy;
using Object = UnityEngine.Object;

namespace BitCraft.UI
{
    public static class RishInput
    {
        public static SapTargets OnFocus => Randy.Body.OnFocus;
        public static SapTargets OnBlur => Randy.Body.OnBlur;

        private static RishRoot _root;
        private static RishRoot Root
        {
            get
            {
                if (_root == null)
                {
                    var roots = Object.FindObjectsOfType<RishRoot>();
                    if (roots != null)
                    {
                        foreach (var root in roots)
                        {
                            if (root.RootType == typeof(Randy.App))
                            {
                                _root = root;
                                break;
                            }
                        }
                    }
                }

                return _root;
            }
        }

        private static RishRoot _worldSpaceRoot;
        private static RishRoot WorldSpaceRoot
        {
            get
            {
                if (_worldSpaceRoot == null)
                {
                    var roots = Object.FindObjectsOfType<RishRoot>();
                    if (roots != null)
                    {
                        foreach (var root in roots)
                        {
                            if (root.RootType == typeof(Randy.WorldSpace.App))
                            {
                                _worldSpaceRoot = root;
                                break;
                            }
                        }
                    }
                }

                return _worldSpaceRoot;
            }
        }
        
        private static bool ShowingMapTrackerMenu { get; set; }

        static RishInput()
        {
            TrackersContext.Menu.OnShow += SetShowingMapTrackerMenu;
        }

        private static void SetShowingMapTrackerMenu(bool value) => ShowingMapTrackerMenu = value;

        public static bool ProcessingEscapeKey => HasKeyboardFocus || Randy.App.ProcessingEscapeKey;

        public static bool HasPointerOver(bool ignoreWorldSpace = true) => Root.HasAnyPointerOver() || ((ShowingMapTrackerMenu || !ignoreWorldSpace) && WorldSpaceRoot.HasAnyPointerOver());
        public static bool HasPointerDown => Root.HasAnyPointerCaptured() || WorldSpaceRoot.HasAnyPointerCaptured();
        public static bool HasKeyboardFocus => Root.HasFocus() || WorldSpaceRoot.HasFocus();
        public static bool WasDragging => BitCraft.UI.Randy.App.LastDraggingFrame >= UnityEngine.Time.frameCount;
    }
}