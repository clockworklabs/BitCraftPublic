using BitCraft.Spacetime;

namespace BitCraft.MobMonitor
{
    public enum Transition
    {
        Idle,
        Awareness,
        Combat,
        Evasion,
        AvoidLights,
    }

    public class StateMachine
    {
        public EnemyEntity entity { get; private set; }
        private AIState current;
        private float nextActionTimestamp;

        private AIState idle;
        private AIState awareness;
        private AIState combat;
        private AIState evasion;
        private AIState avoidLights;

        public string currentStateType => current.GetType().ToString();

        internal static StateMachine CreateDefault(EnemyEntity owningEntity)
        {
            var sm = new StateMachine();
            sm.entity = owningEntity;

            sm.idle = new IdleState(sm);
            sm.awareness = new AwarenessState(sm);
            sm.combat = new CombatState(sm);
            sm.evasion = new EvasionState(sm);
            sm.avoidLights = new AvoidingLightState(sm);

            sm.current = sm.idle;

            return sm;
        }

        internal bool WillDespawn()
        {
            if (MobMonitor.GetHerd(entity.herdEntityId, out var herd))
            {
                // this mob should no longer be active at that time of day. It will despawn as soon as it's out of combat.
                if (current == combat)
                {
                    return false;
                }
                return !herd.IsActiveTimeOfDay() || herd.destroyed;
            }
            // herdless mobs are handled elsewhere, but this shouldn't happen anyways
            return false;
        }

        internal void Destroy()
        {
            if (current != null)
            {
                current.OnLeave();
            }
        }

        internal void Tick()
        {
            // Scan, act and move
            current.ScanSurroundings();

            var (transition, nextTimestamp) = current.Tick(Time.RealtimeSinceStartup >= nextActionTimestamp);
            entity.Move();

            // Schedule next action
            if (nextTimestamp.HasValue)
            {
                nextActionTimestamp = nextTimestamp.Value;
            }

            // Transition to new state
            if (transition.HasValue)
            {
                switch (transition.Value)
                {
                    case Transition.Idle:
                        if (current != idle)
                        {
                            current.OnLeave();
                            idle.OnEnter();
                            current = idle;
                        }
                        break;
                    case Transition.Awareness:
                        if (current != awareness)
                        {
                            current.OnLeave();
                            awareness.OnEnter();
                            current = awareness;
                        }
                        break;
                    case Transition.Combat:
                        if (current != combat)
                        {
                            current.OnLeave();
                            combat.OnEnter();
                            current = combat;
                        }
                        break;
                    case Transition.Evasion:
                        if (current != evasion)
                        {
                            current.OnLeave();
                            evasion.OnEnter();
                            current = evasion;
                        }
                        break;
                    case Transition.AvoidLights:
                        if (current != avoidLights)
                        {
                            current.OnLeave();
                            avoidLights.OnEnter();
                            current = avoidLights;
                        }
                        break;
                }
            }
        }
    }
}