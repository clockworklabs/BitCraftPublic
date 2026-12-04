using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public struct ContinueAggressively { }

public class WaitForYieldInstruction : CustomYieldInstruction
{
    bool isRunning;

    private MonoBehaviour mono;
    private Coroutine coroutine;
    private YieldInstruction yieldInstruction;

    public Coroutine Coroutine
    {
        get
        {
            return coroutine;
        }
    }

    public WaitForYieldInstruction(MonoBehaviour mono, YieldInstruction yieldInstruction)
    {
        this.mono = mono;
        this.yieldInstruction = yieldInstruction;
        this.coroutine = mono.StartCoroutine(IEWaitForYieldInstruction());
    }

    public IEnumerator IEWaitForYieldInstruction()
    {
        isRunning = true;
        yield return yieldInstruction;
        isRunning = false;
    }

    public override bool keepWaiting
    {
        get
        {
            return isRunning;
        }
    }
}

public class Zilean : MonoBehaviour
{
    private static readonly List<List<IEnumerator>> routines = new List<List<IEnumerator>>(128);
    private static readonly List<List<IEnumerator>> aggressiveRoutines = new List<List<IEnumerator>>(128);
    private static readonly Stopwatch watch = new Stopwatch();
    public static int MAXFrameMilliseconds = 15;

    private static Zilean shared;

    private void Awake()
    {
        shared = this;
    }

    // Update is called once per frame
    private void Update()
    {
        ProcessFrame();
    }

    // NOTE: This is not compatible with WaitForFixedUpdate
    public static IEnumerator StartAggressiveRoutine(IEnumerator routine)
    {
        routines.Add(new List<IEnumerator> { routine });
        return routine;
    }

    public static void StopAggressiveRoutine(IEnumerator routine)
    {
        for (var i = 0; i < routines.Count; i++)
        {
            var r = routines[i];
            if (r == routine)
            {
                routines[i] = routines[routines.Count - 1];
                routines.RemoveAt(routines.Count - 1);
                break;
            }
        }
    }

    public static Coroutine StartRoutine(IEnumerator routine)
    {
        return shared.StartCoroutine(routine);
    }

    public static void StopRoutine(IEnumerator routine)
    {
        shared.StopCoroutine(routine);
    }

    public static void ProcessFrame()
    {
        watch.Restart();

        // Run routines
        for (var i = 0; i < routines.Count;)
        {
            var routineStack = routines[i];
            var currentRoutine = routineStack[routineStack.Count - 1];
            var stillActive = currentRoutine.MoveNext();
            if (!stillActive)
            {
                if (routineStack.Count == 1)
                {
                    // If the last one is removed it this will be a no op
                    routines[i] = routines[routines.Count - 1];
                    routines.RemoveAt(routines.Count - 1);
                    continue;
                }

                routineStack.RemoveAt(routineStack.Count - 1);
                i++;
                continue;
            }

            var currentInstruction = currentRoutine.Current;
            // TODO: Maybe have another type of Zilean instruction that lets us do
            // async stuff without burning the CPU.
            // TODO: I would also love to be able to figure out a way that this could be
            // compatible with existing Coroutines so that everything would work normally
            // with one function. We could have an instruction like `new ContinueAggressively()`
            // or something. In order to do that, we'd need to be able to execute YieldInstructions
            // though and I don't know how to do that.
            if (currentInstruction is ContinueAggressively)
            {
                // Remove it from routines and add it to aggressive routines
                var routine = routines[i];
                routines[i] = routines[routines.Count - 1];
                routines.RemoveAt(routines.Count - 1);

                aggressiveRoutines.Add(routine);
            }
            else if (currentInstruction == null)
            {
                // Do nothing
            }
            else if (currentInstruction is YieldInstruction)
            {
                var customYieldInstruction = new WaitForYieldInstruction(
                    shared,
                    (YieldInstruction)currentInstruction
                );
                routineStack.Add(customYieldInstruction);
            }
            else if (currentInstruction is IEnumerator)
            {
                routineStack.Add((IEnumerator)currentInstruction);
            }
            i++;
        }

        while (aggressiveRoutines.Count > 0 && watch.ElapsedMilliseconds < MAXFrameMilliseconds)
        {
            // Tick all routines that are active
            for (var j = 0; j < aggressiveRoutines.Count;)
            {
                var routineStack = aggressiveRoutines[j];
                var currentRoutine = routineStack[routineStack.Count - 1];
                var stillActive = currentRoutine.MoveNext();
                if (!stillActive)
                {
                    if (routineStack.Count == 1)
                    {
                        // Also remove the index from the aggressive routines
                        aggressiveRoutines[j] = aggressiveRoutines[aggressiveRoutines.Count - 1];
                        aggressiveRoutines.RemoveAt(aggressiveRoutines.Count - 1);
                        continue;
                    }

                    // The last instruction was to continue aggressively
                    // continue to execute the next routine in the stack aggressively
                    routineStack.RemoveAt(routineStack.Count - 1);
                    j++;
                    continue;
                }

                var currentInstruction = currentRoutine.Current;
                if (currentInstruction is ContinueAggressively)
                {
                    j++;
                    continue; // ...aggressively
                }

                // Then execute the current instruction
                if (currentInstruction == null)
                {
                    // Do nothing
                }
                else if (currentInstruction is YieldInstruction)
                {
                    var customYieldInstruction = new WaitForYieldInstruction(
                        shared,
                        (YieldInstruction)currentInstruction
                    );
                    routineStack.Add(customYieldInstruction);
                }
                else if (currentInstruction is IEnumerator)
                {
                    routineStack.Add((IEnumerator)currentInstruction);
                }

                // Otherwise revert to executing this as a normal coroutine by
                // removing us from the aggressive list
                // NOTE: do not increment j here
                var aggressiveRoutine = aggressiveRoutines[j];
                aggressiveRoutines[j] = aggressiveRoutines[aggressiveRoutines.Count - 1];
                aggressiveRoutines.RemoveAt(aggressiveRoutines.Count - 1);

                // Add it back to the normal routines
                routines.Add(aggressiveRoutine);
            }
        }
    }
}