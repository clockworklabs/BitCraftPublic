using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Multiplatform
{
    public static class PlatformEmulation
    {
        private const string BaseMenuName = "BitCraft/Platform Emulation/";

        private static object GameViewSizesGroup { get; }
        private static MethodInfo GameViewGetSizesDisplayTextsMethod { get; }
        private static MethodInfo GameViewAddCustomSizeMethod { get; }

        private static Platform CurrentTarget
        {
            get => Multi.Platform;
            set
            {
                EditorPrefs.SetInt("MultiplatformEmulation", value);

                if (!AutoSize)
                {
                    return;
                }

                if (value.Is(PlatformGroup.Desktop))
                {
                    SetDesktopGameViewSize();
                }
                else
                {
                    SetMobileGameViewSize();
                }
            }
        }

        private static bool AutoSize
        {
            get => EditorPrefs.GetBool("MultiplatformEmulationAutoSize", true);
            set => EditorPrefs.SetBool("MultiplatformEmulationAutoSize", value);
        }

        static PlatformEmulation()
        {
            var sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
            var singleType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var instanceProp = singleType.GetProperty("instance");
            var groupMethod = sizesType.GetMethod("GetGroup");
            var gameViewSizesInstance = instanceProp?.GetValue(null, null);
            GameViewSizesGroup = groupMethod?.Invoke(gameViewSizesInstance, new object[] { (int)GameViewSizeGroupType.Standalone });
            GameViewGetSizesDisplayTextsMethod = GameViewSizesGroup?.GetType().GetMethod("GetDisplayTexts");
            GameViewAddCustomSizeMethod = GameViewSizesGroup?.GetType().GetMethod("AddCustomSize");
        }

        private static int FindGameViewSize(int width, int height)
        {
            if (!(GameViewGetSizesDisplayTextsMethod?.Invoke(GameViewSizesGroup, null) is string[] displayTexts))
            {
                return -1;
            }
            for (int i = 0, n = displayTexts.Length; i < n; i++)
            {
                var display = displayTexts[i];
                if (!display.Contains($"({width}x{height})"))
                {
                    continue;
                }

                return i;
            }

            return -1;
        }

        private static void AddGameViewSize(int width, int height, string name)
        {
            var gvsType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
            var ctor = gvsType.GetConstructor(new[] { typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType"), typeof(int), typeof(int), typeof(string) });
            if (ctor == null)
            {
                return;
            }
            var newSize = ctor.Invoke(new object[] { 1, width, height, name });
            GameViewAddCustomSizeMethod?.Invoke(GameViewSizesGroup, new[] { newSize });
        }

        private static void SetGameViewSize(int index)
        {
            if (index < 0)
            {
                return;
            }

            var gvWndType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            var gvWnd = EditorWindow.GetWindow(gvWndType);
            var sizeSelectionCallback = gvWndType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            sizeSelectionCallback?.Invoke(gvWnd, new object[] { index, null });
        }

        private static void SetMobileGameViewSize()
        {
            var index = FindGameViewSize(1080, 2223);
            if (index < 0)
            {
                AddGameViewSize(1080, 2223, "Mobile");
                index = FindGameViewSize(1080, 2223);
            }

            SetGameViewSize(index);
        }

        private static void SetDesktopGameViewSize()
        {
            var index = FindGameViewSize(3840, 2160);
            if (index < 0)
            {
                AddGameViewSize(3840, 2160, "Desktop");
                index = FindGameViewSize(3840, 2160);
            }

            SetGameViewSize(index);
        }

        private static class AndroidMenu
        {
            private const string MenuName = BaseMenuName + "Android";
            private static readonly Platform Target = Platform.Android;

            [MenuItem(MenuName)]
            private static void Select()
            {
                CurrentTarget = Target;
            }

            [MenuItem(MenuName, true)]
            private static bool ToggleActionValidate()
            {
                Menu.SetChecked(MenuName, CurrentTarget == Target);
                return true;
            }
        }

        private static class IOSMenu
        {
            private const string MenuName = BaseMenuName + "iOS";
            private static readonly Platform Target = Platform.iOS;

            [MenuItem(MenuName)]
            private static void Select()
            {
                CurrentTarget = Target;
            }

            [MenuItem(MenuName, true)]
            private static bool ToggleActionValidate()
            {
                Menu.SetChecked(MenuName, CurrentTarget == Target);
                return true;
            }
        }

        private static class WindowsMenu
        {
            private const string MenuName = BaseMenuName + "Windows";
            private static readonly Platform Target = Platform.Windows;

            [MenuItem(MenuName)]
            private static void Select()
            {
                CurrentTarget = Target;
            }

            [MenuItem(MenuName, true)]
            private static bool ToggleActionValidate()
            {
                Menu.SetChecked(MenuName, CurrentTarget == Target);
                return true;
            }
        }

        private static class MacMenu
        {
            private const string MenuName = BaseMenuName + "Mac";
            private static readonly Platform Target = Platform.Mac;

            [MenuItem(MenuName)]
            private static void Select()
            {
                CurrentTarget = Target;
            }

            [MenuItem(MenuName, true)]
            private static bool ToggleActionValidate()
            {
                Menu.SetChecked(MenuName, CurrentTarget == Target);
                return true;
            }
        }

        private static class WebGLMenu
        {
            private const string MenuName = BaseMenuName + "WebGL";
            private static readonly Platform Target = Platform.WebGL;

            [MenuItem(MenuName)]
            private static void Select()
            {
                CurrentTarget = Target;
            }

            [MenuItem(MenuName, true)]
            private static bool ToggleActionValidate()
            {
                Menu.SetChecked(MenuName, CurrentTarget == Target);
                return true;
            }
        }

        private static class AutoSizeMenu
        {
            private const string MenuName = BaseMenuName + "AutoSize";

            [MenuItem(MenuName, priority = 0)]
            private static void Select()
            {
                AutoSize = !AutoSize;
            }

            [MenuItem(MenuName, true)]
            private static bool ToggleActionValidate()
            {
                Menu.SetChecked(MenuName, AutoSize);
                return true;
            }
        }
    }
}