using BitCraft.Spacetime;

namespace BitCraft.Audio
{
    public class DeathAudio
    {
        private DeathAudioMap _map;

        public DeathAudio(DeathAudioMap map)
        {
            _map = map;

            SpacetimeService.conn.Db.HealthState.OnUpdate += HealthStateOnOnUpdate;
        }

        private void HealthStateOnOnUpdate(EventContext dbEvent, HealthState oldvalue, HealthState newvalue)
        {
            bool died = oldvalue.Health > 0 && newvalue.Health <= 0;
            if (!died)
            {
                return;
            }

            var entityId = newvalue.EntityId;
            if (!EnemyState.TryGet(entityId, out var enemyState))
            {
                return;
            }
            if (!MainSceneController.Shared.VisibleEntityManager.Enemies.TryGetValue(entityId, out var entity))
            {
                return;
            }

            var type = enemyState.EnemyType;

            if (_map.GetEntry(type.ToString(), out var entry))
            {
                Audio.PlayOneShot(entry.deathAudio, entity.transform.position);
            }
        }
    }
}