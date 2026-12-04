using BitCraft.Spacetime;

namespace BitCraft.Audio
{
    public class RuinsCollapseAudio
    {
        private RuinsCollapseAudioMap map;

        private AudioInstance collapseLoop;
        private bool wasCollapsing = false;

        public RuinsCollapseAudio(RuinsCollapseAudioMap map)
        {
            this.map = map;

            if (!map.CollapsingLoop.IsNull)
                collapseLoop = Audio.CreateInstance(map.CollapsingLoop);

            Dimensions.OnDimensionCollapseTimerStart += RefreshCollapsing; // When the player triggers a collapse
            GameInitializer.OnLoadingScreenEnd += RefreshCollapsing; // When entering or exiting a ruin, or logging in, or being teleported out.
            SpacetimeService.conn.Db.ServerTeleportEvent.OnInsert += ServerTeleportEvent_OnInsert; // When being forced out of a collapsed ruin
        }

        private void ServerTeleportEvent_OnInsert(EventContext _, ServerTeleportEvent teleportEvent)
        {
            if (teleportEvent.PlayerEntityId == Player.LocalEntityId && teleportEvent.Reason == ServerTeleportReason.RuinCollapse)
                Audio.PlayOneShot(map.FinalCollapse);
        }

        private void RefreshCollapsing()
        {
            bool isCollapsing = IsCurrentDimensionCollapsing();

            if (isCollapsing && !wasCollapsing)
                PlayCollapseLoop();

            if (!isCollapsing && wasCollapsing)
                StopCollapseLoop();

            wasCollapsing = isCollapsing;
        }

        private void PlayCollapseLoop()
        {
            if (collapseLoop)
                collapseLoop.Play();
        }

        private void StopCollapseLoop()
        {
            if (collapseLoop)
                collapseLoop.Stop(true);
        }

        private bool IsCurrentDimensionCollapsing()
        {
            if (Dimensions.CurrentDimension == null)
                return false;

            return Dimensions.CurrentDimension.CollapseTimestamp >= (ulong)ServerTime.CurrentTime;
        }
    }
}