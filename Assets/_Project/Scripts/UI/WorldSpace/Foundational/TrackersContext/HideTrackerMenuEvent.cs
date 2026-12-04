using UnityEngine.UIElements;

namespace BitCraft.UI.Randy.WorldSpace
{
    public class HideTrackerMenuEvent : EventBase<HideTrackerMenuEvent>
    {
        public HideTrackerMenuEvent() => LocalInit();

        protected override void Init()
        {
            base.Init();
            LocalInit();
        }

        private void LocalInit()
        {
            tricklesDown = true;
            bubbles = true;
        }
        
        public static HideTrackerMenuEvent GetPooled(IEventHandler target)
        {
            var pooled = EventBase<HideTrackerMenuEvent>.GetPooled();
            pooled.target = target;

            return pooled;
        }
    }
}