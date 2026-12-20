using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BitCraft.UI.Randy;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine.InputSystem;

namespace BitCraft
{
    public static class InputActionUtils
    {
        private static readonly StringBuilder StringBuilder = new();
        private static readonly StringBuilder IconStringBuilder = new();

        private static bool IsModifier(InputControl inputControl) => inputControl.usages.Any(y => y == "Modifier");

        private static IEnumerable<InputControl> GetInputControls(InputAction inputAction, int bindingIndex)
        {
            foreach (var index in GetBindingIndices(inputAction, bindingIndex))
            {
                var path = inputAction.bindings[index].effectivePath;
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                var control = inputAction.controls.FirstOrDefault(x => InputControlPath.Matches(path, x));
                if (control != null)
                {
                    yield return control;
                }
            }
        }

        public static IEnumerable<int> GetBindingIndices(InputAction inputAction, int bindingIndex)
        {
            if (!inputAction.bindings[bindingIndex].isComposite)
            {
                yield return bindingIndex;
                yield break;
            }

            for (var i = bindingIndex + 1; i < inputAction.bindings.Count; i++)
            {
                var binding = inputAction.bindings[i];

                if (!binding.isPartOfComposite)
                {
                    break;
                }

                yield return i;
            }
        }

        public static string GetBindingDisplayString(IEnumerable<InputControl> inputControls)
        {
            StringBuilder.Clear();

            foreach (var inputControl in inputControls)
            {
                if (StringBuilder.Length != 0)
                {
                    StringBuilder.Append("+");
                }

                StringBuilder.Append(inputControl.shortDisplayName ?? inputControl.displayName);
            }

            return StringBuilder.ToString();
        }

        public static string GetBindingDisplayString(InputAction inputAction, int bindingIndex) => GetBindingDisplayString(GetInputControls(inputAction, bindingIndex)
                                                                                                                                    .OrderByDescending(IsModifier)
                                                                                                                                    .ThenBy(x => x.displayName));

        [RequiresManagedContext]
        public static Element CreateHotkeyUI(InputAction inputAction, int size)
        {
            if (inputAction == null) return Element.Null;

            var hotkeys = new RishList<RishString>();
            GetHotkeys(inputAction, hotkey =>
            {
                hotkeys.Add(hotkey);
            });

            return Hotkey.Create(hotkeys: hotkeys, size: size);
        }

        public static string GetIconDisplayString(InputAction inputAction, bool wrapInIconStyle = true)
        {
            if (inputAction == null) return null;

            IconStringBuilder.Clear();

            GetHotkeys(inputAction, hotkey =>
            {
                if (string.IsNullOrWhiteSpace(hotkey)) return;
                if (IconStringBuilder.Length > 0)
                {
                    IconStringBuilder.Append(wrapInIconStyle
                        ? $" <style=icon>{{0}}</style> |~{BasicIcons.Plus}"
                        : $" {{0}} |~{BasicIcons.Plus}");
                }
                var icon = BasicIcons.FromHotkey(hotkey);
                IconStringBuilder.Append(wrapInIconStyle
                    ? $"<style=icon>{{0}}</style>|~{icon}"
                    : icon);
            });

            return IconStringBuilder.ToString();
        }

        private static void GetHotkeys(InputAction inputAction, Action<string> onHotkey)
        {
            if (inputAction == null || onHotkey == null) return;

            for (var i = 0; i < inputAction.bindings.Count; i++)
            {
                var binding = inputAction.bindings[i];
                if (binding.isPartOfComposite)
                {
                    continue;
                }

                var bindingDisplayString = GetBindingDisplayString(inputAction, i);
                if (string.IsNullOrEmpty(bindingDisplayString))
                {
                    continue;
                }

                foreach (var hotkey in bindingDisplayString.Split('+'))
                {
                    onHotkey(hotkey);
                }
            }
        }
    }
}