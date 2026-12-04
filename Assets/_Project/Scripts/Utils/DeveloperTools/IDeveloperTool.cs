using UnityEngine;

namespace BitCraft.DeveloperTools
{
    public interface IDeveloperTool
    {
        bool IsEnabled { get; }
        string Name { get; }
        KeyCode Hotkey { get; }
        bool MustEnableInSettings => false;
        bool HotKeyModifierShift => false;
        void OnToggle();
        void DoGUI();
        void DoUpdate();
    }
}