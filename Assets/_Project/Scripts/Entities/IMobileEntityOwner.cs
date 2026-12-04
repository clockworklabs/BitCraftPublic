using BitCraft.Spacetime;
using BitCraft;

public interface IMobileEntityOwner
{
    bool CanRefreshPosition();

    bool UseRootMotion();

    void OnCancelMove();

    void CancelAnimation(ReducerEventContext ev);

    void AnimateEvent (Reducer reducer, FloatHexTile origin, float duration);

    Reducer BuildMoveReducer(WorldPathFinder.MoveType moveType, OffsetCoordinatesFloat origin, OffsetCoordinatesFloat destination, float duration);

    void SendMoveRequest(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, bool isEnd, float duration);

    // Called from the move handler for local entity
    void CancelMove(ReducerEventContext ev);

    // Called from the move handler for remote entities
    void InterpolateMove(ReducerEventContext ev, FloatHexTile origin, FloatHexTile destination);

    float GetDurationFromEvent(Reducer reducer);

    public virtual void OnMovingToNextNode() { }

    public virtual void SetJumpUpTrigger() { }
    public virtual void SetJumpDownTrigger() { }

}