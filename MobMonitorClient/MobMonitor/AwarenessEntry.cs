public class AwarenessEntry
{
    public float interestScore;           // could be for evading, for attacking, for interacting with.
    public bool reachable;              // either no pathfinding or illuminated
    public float nextReachableScan;
    public float threat;
    public bool canBeAttacked;          // Light only influence targets that can be attacked
}
