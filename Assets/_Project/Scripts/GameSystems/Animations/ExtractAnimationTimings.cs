using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

#if UNITY_EDITOR
using UnityEditor.Animations;
#endif

[TypeInfoBox("To set up timings for a new extract animation, add 'ExtractSpeed' as a speed multiplier parameter " +
             "to the start, loop, and idle states of the extract animation, then hit refresh. You may have to manually put in " +
             "an impact percent if it's not been marked with an animation event, just eyeball it from the clip ;)")]
public class ExtractAnimationTimings : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public float impactTimePercent;

        [HideInInspector]
        public string animationStartStateName;

        [HideInInspector]
        public int animationStartStateHash;

        [HideInInspector]
        public int animationLoopStateHash;

        [HideInInspector]
        public int animationIdleStateHash;

        [ReadOnly]
        public float startToImpactTime;

        [ReadOnly]
        public float impactToImpactTime;
    }

#if UNITY_EDITOR
    [SerializeField]
    private AnimatorController playerAnimatorController;
#endif

    [SerializeField, ListDrawerSettings(ListElementLabelName = "animationStartStateName")]
    private List<Entry> entries = new();

    public const string ExtractSpeedParamName = "ExtractSpeed";

    private Dictionary<int, Entry> _startStateNameHashLookup;

    public bool TryGetEntry(int stateHash, out Entry entry)
    {
        if (_startStateNameHashLookup == null)
            _startStateNameHashLookup = entries.ToDictionary(entry => entry.animationStartStateHash);

        return _startStateNameHashLookup.TryGetValue(stateHash, out entry);
    }

#if UNITY_EDITOR
    [Button(Icon = SdfIconType.ArrowClockwise, ButtonHeight = 30, Stretch = false, ButtonAlignment = 0),
     PropertyOrder(-1)]
    public void Refresh()
    {
        var animStateNames = StaticDataHelper.LoadGlobals<AnimationSet>()
            .Select(s => s.StartAnimation).Distinct().ToList();

        var extractStartStates = playerAnimatorController.layers
            .SelectMany(layer => GetAllStatesInStateMachine(layer.stateMachine))
            .Where(state => animStateNames.Contains(state.name))
            .Where(state => state.speedParameterActive && state.speedParameter == ExtractSpeedParamName);

        foreach (var state in extractStartStates)
        {
            var entry = entries.FirstOrDefault(entry => entry.animationStartStateName == state.name);
            bool doesntExist = string.IsNullOrEmpty(entry.animationStartStateName);
            if (doesntExist)
            {
                entry = new Entry() { animationStartStateName = state.name };
                entries.Add(entry);
            }

            UpdateEntry(entries.IndexOf(entry), state);
        }
    }

    private IEnumerable<AnimatorState> GetAllStatesInStateMachine(AnimatorStateMachine machine)
    {
        foreach (var state in machine.states)
            yield return state.state;

        foreach (var m in machine.stateMachines)
        {
            var subStates = GetAllStatesInStateMachine(m.stateMachine);
            foreach (var state in subStates)
                yield return state;
        }
    }

    private void UpdateEntry(int index, AnimatorState startState)
    {
        var entry = entries[index];

        var startToLoop = startState.transitions[0];
        var loopState = startToLoop.destinationState;

        entry.animationStartStateHash = startState.nameHash;
        entry.animationLoopStateHash = loopState.nameHash;

        var idleState = GetIdleStateFromLoop(loopState);
        if (idleState != null)
        {
            entry.animationIdleStateHash = idleState.nameHash;
            entry = UpdateEntryTwoLoopStates(entry, startState, loopState, idleState);
        }
        else
        {
            entry = UpdateEntryOneLoopState(entry, startState, loopState);
        }

        entries[index] = entry;
    }

    private Entry UpdateEntryOneLoopState(Entry entry, AnimatorState startState, AnimatorState loopState)
    {
        var startToLoop = startState.transitions[0];

        var startClip = startState.motion as AnimationClip;
        var loopClip = loopState.motion as AnimationClip;

        if (Mathf.Approximately(entry.impactTimePercent, 0))
            entry.impactTimePercent = GuessImpactTime(loopClip) / loopClip.length;

        float startToImpact =
            startToLoop.exitTime * startClip.length / startState.speed
            + entry.impactTimePercent * loopClip.length / loopState.speed;

        float impactToImpact = loopClip.length / loopState.speed;

        entry.startToImpactTime = startToImpact;
        entry.impactToImpactTime = impactToImpact;

        return entry;
    }

    private Entry UpdateEntryTwoLoopStates(Entry entry, AnimatorState startState, AnimatorState loopState,
        AnimatorState idleState)
    {
        var startToLoop = startState.transitions[0];
        var loopToIdle = loopState.transitions[0];
        var idleToLoop = idleState.transitions[0];

        var startClip = startState.motion as AnimationClip;
        var loopClip = loopState.motion as AnimationClip;
        var idleClip = idleState.motion as AnimationClip;

        if (Mathf.Approximately(entry.impactTimePercent, 0))
            entry.impactTimePercent = GuessImpactTime(loopClip) / loopClip.length;

        float startToImpact =
            startToLoop.exitTime * startClip.length / startState.speed
            + entry.impactTimePercent * loopClip.length / loopState.speed;

        float impactToImpact =
            (loopToIdle.exitTime - entry.impactTimePercent) * loopClip.length / loopState.speed
            + idleToLoop.exitTime * idleClip.length / idleState.speed
            + entry.impactTimePercent * loopClip.length / loopState.speed;

        entry.startToImpactTime = startToImpact;
        entry.impactToImpactTime = impactToImpact;

        return entry;
    }

    private float GuessImpactTime(AnimationClip clip)
    {
        var animEvent = clip.events.FirstOrDefault(ev =>
            ev.stringParameter.Contains("TrueImpact", StringComparison.InvariantCultureIgnoreCase));
        if (animEvent == null)
            animEvent = clip.events.FirstOrDefault(ev =>
                ev.stringParameter.Contains("Impact", StringComparison.InvariantCultureIgnoreCase));

        return animEvent?.time ?? 0;
    }

    private AnimatorState GetIdleStateFromLoop(AnimatorState loopState)
    {
        if (loopState.transitions == null)
            return null;

        var transition = loopState.transitions.FirstOrDefault(
            t => t.destinationState != null &&
                 t.destinationState.name.EndsWith("Idle",
                     StringComparison.InvariantCultureIgnoreCase));

        return transition ? transition.destinationState : null;
    }
#endif
}