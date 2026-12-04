using BitCraft.Spacetime;
using MS.Shell.Editor;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Cheats
{
    public abstract class CheatTab
    {
        protected GUIStyle EvenStyle { get; private set; }
        protected GUIStyle OddStyle { get; private set; }

        public void Init(GUIStyle evenStyle, GUIStyle oddStyle)
        {
            EvenStyle = evenStyle;
            OddStyle = oddStyle;
        }

        public abstract void OnPlayMode(bool playMode);

        public void Render(ulong playerId, bool isInteractable)
        {
            RenderHeader();
            EditorGUILayout.Space();
            RenderCheatArea(playerId, isInteractable);
        }

        protected abstract void RenderHeader();
        protected abstract void RenderCheatArea(ulong playerId, bool isInteractable);
    }
}