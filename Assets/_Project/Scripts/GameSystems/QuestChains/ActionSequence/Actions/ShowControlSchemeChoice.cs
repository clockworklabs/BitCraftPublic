using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public class ShowControlSchemeChoice : AtomicAction
    {
        public static event Action OnShowRequested;
        public static event Action OnHideRequested;
        public static bool IsActive => _visibleInstance != null;
        private static ShowControlSchemeChoice _visibleInstance;

        public override string Description => "Shows a window where the player can choose between click to move or WASD.";

        public override void Execute()
        {
            _visibleInstance = this;
            OnShowRequested?.Invoke();
        }

        public static void NotifyChoiceMade()
        {
            _visibleInstance?.Done();
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
            OnHideRequested?.Invoke();
        }

        public override void Cleanup()
        {
            _visibleInstance = null;
        }
    }
}