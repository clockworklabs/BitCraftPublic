using System;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

public class AnimationSpeedController
{
    private readonly ExtractAnimationTimings _timings;
    private readonly Animator _animator;
    private readonly int _paramNameHash;

    private bool _wasInSpeedControlledState;
    private ExtractAnimationTimings.Entry? _currentTimings;
    private float _actionDuration;
    private float _lastActualImpactTimestamp;
    private float _nextProjectedImpactTimestamp;
    private float _loopTimePrevFrame;
    private float _currentSpeedMultiplier;

    private const PlayerActionLayer SpeedControlledLayer =
        PlayerActionLayer.Base;
    private static readonly PlayerActionType[] SpeedControlledStates =
    {
        PlayerActionType.Extract,
        //PlayerActionType.Craft,
        PlayerActionType.Build,
        PlayerActionType.Deconstruct,
        PlayerActionType.Terraform,
        PlayerActionType.ConvertItems,
        // TODO: Make a PlayerActionType.PlaceResource.
    };

    public AnimationSpeedController(ExtractAnimationTimings timings, Animator animator)
    {
        _timings = timings;
        _animator = animator;
        _paramNameHash = Animator.StringToHash(ExtractAnimationTimings.ExtractSpeedParamName);
        _animator.SetFloat(_paramNameHash, 1);
    }

    public void UpdateFromStateUpdate(EventContext dbEvent, PlayerActionState oldValue, PlayerActionState newValue)
    {
        if (newValue.Layer != SpeedControlledLayer)
        {
            return;
        }
        if (newValue.ActionType == oldValue.ActionType && newValue.WasConsumed)
        {
            return; //Ignore action validation updates
        }

        var isInSpeedControlledState = SpeedControlledStates.Contains(newValue.ActionType);

        if (isInSpeedControlledState && !_wasInSpeedControlledState)
        {
            OnControlStart(newValue.DurationFloat);
        }
        else if (!isInSpeedControlledState && _wasInSpeedControlledState)
        {
            OnControlEnd();
        }

        if (isInSpeedControlledState)
        {
            _actionDuration = newValue.DurationFloat;
            SetAnimSpeedToImpactIn(_actionDuration, false);
            _nextProjectedImpactTimestamp = Time.time + _actionDuration;
        }
        else
        {
            _animator.SetFloat(_paramNameHash, 1);
        }
    }

    private void OnControlStart(float actionDuration)
    {
        _wasInSpeedControlledState = true;
        _currentTimings = null;
        _animator.SetFloat(_paramNameHash, 1);
        _currentSpeedMultiplier = 1.0f;
        _lastActualImpactTimestamp = Time.time;
        _nextProjectedImpactTimestamp = Time.time + actionDuration;
    }

    private void OnControlEnd()
    {
        _currentTimings = null;
        _wasInSpeedControlledState = false;
    }

    /// <summary>
    /// Does some math such that the next or next-next visible impact in animation will hit in <paramref name="duration"/> seconds,
    /// whichever one would look better.
    /// </summary>
    private void SetAnimSpeedToImpactIn(float duration, bool firstSwing)
    {
        if (!_currentTimings.HasValue)
            return;

        float timeSinceLastImpact = Time.time - _lastActualImpactTimestamp;
        float timeToProjectedImpact = _nextProjectedImpactTimestamp - Time.time;
        float nearestImpactTimestamp = Mathf.Abs(timeSinceLastImpact) < Mathf.Abs(timeToProjectedImpact)
            ? _lastActualImpactTimestamp
            : _nextProjectedImpactTimestamp;

        float timeToNearestImpact = Time.time - nearestImpactTimestamp;
        float baseSwingTime = firstSwing ? _currentTimings.Value.startToImpactTime : _currentTimings.Value.impactToImpactTime;
        float timeToNextImpactAtCurrentSpeed = baseSwingTime / _currentSpeedMultiplier - timeToNearestImpact;
        float speedScalingRequiredForActionDuration = timeToNextImpactAtCurrentSpeed / duration;

        _currentSpeedMultiplier *= speedScalingRequiredForActionDuration;

        // Safety clamping for now, shared crafts would somehow create a duration of close to 0.
        _currentSpeedMultiplier = Mathf.Clamp(_currentSpeedMultiplier, 0.01f, 3.0f);

        _animator.SetFloat(_paramNameHash, _currentSpeedMultiplier);
    }

    public void Update()
    {
        if (!_wasInSpeedControlledState)
        {
            return;
        }

        if (!_currentTimings.HasValue)
        {
            if (TryGetTimingsForCurrentAnimation())
            {
                float timeToImpact = _nextProjectedImpactTimestamp - Time.time;
                SetAnimSpeedToImpactIn(timeToImpact, true);
            }
            else
            {
                return;
            }
        }

        var stateInfo = _animator.GetCurrentAnimatorStateInfo(0);
        var isInLoopState = stateInfo.shortNameHash == _currentTimings.Value.animationLoopStateHash;
        if (!isInLoopState)
            return;

        float loopTime = stateInfo.normalizedTime % 1.0f;
        bool animImpactOccurred = loopTime > _currentTimings.Value.impactTimePercent &&
                                  _loopTimePrevFrame < _currentTimings.Value.impactTimePercent;

        if (animImpactOccurred)
        {
            float impactLerp = Mathf.InverseLerp(_loopTimePrevFrame, loopTime, _currentTimings.Value.impactTimePercent);
            _lastActualImpactTimestamp = Mathf.Lerp(Time.time - Time.deltaTime, Time.time, impactLerp);
            _nextProjectedImpactTimestamp = _lastActualImpactTimestamp + _currentTimings.Value.impactToImpactTime / _currentSpeedMultiplier;
        }

        _loopTimePrevFrame = loopTime;
    }

    private bool TryGetTimingsForCurrentAnimation()
    {
        var stateHash = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash;

        if (_timings.TryGetEntry(stateHash, out var entry))
        {
            _currentTimings = entry;
            return true;
        }

        return false;
    }
}