using BitCraft.Spacetime;

public class MoveAnimator
{
    public const float STEP_UP_DURATION = 12f / 24f;
    public const float HOIST_DROP_DURATION = 18f / 24f;
    public const float SWIM_HOIST_DURATION = 19f / 24f;
    public const float WALK_TO_SWIM_DURATION = 21f / 24f;
    public const float DOWN1_SWIM_DURATION = 25f / 24f;
}

public class DeployableEntity
{
    public static DeployableEntity Local => null;

    public _Description Description;
    public class _Description
    {
        public int PathfindingId;
        public List<MovementSpeed> Speed;
    }
}