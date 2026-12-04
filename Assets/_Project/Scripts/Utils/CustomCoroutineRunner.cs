using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using System;
using System.Reflection;

public class CustomCoroutine
{
    public Stack<IEnumerator> CoroutineStack;
    public object YieldInstruction;
    public float SecDelayEndTimestamp;
}

public class CustomCoroutineRunner
{
    private static FieldInfo Field_WaitForSeconds_Seconds = typeof(WaitForSeconds).GetField("m_Seconds", BindingFlags.NonPublic | BindingFlags.Instance);

    private List<CustomCoroutine> Coroutines = new List<CustomCoroutine>(8);
    private List<CustomCoroutine> NewlyAddedCoroutines = new List<CustomCoroutine>(4);
    private bool AreCoroutinesBeingUpdated;

    public CustomCoroutine StartCoroutine(IEnumerator coroutine)
    {
        var c = new CustomCoroutine()
        {
            CoroutineStack = new Stack<IEnumerator>()
        };
        c.CoroutineStack.Push(coroutine);
        if (AreCoroutinesBeingUpdated)
        {
            NewlyAddedCoroutines.Add(c); //Don't add coroutines while a tick is happening to prevent weird behavior
        }
        else
        {
            Coroutines.Add(c);
        }
        return c;
    }

    public void StopCoroutine(CustomCoroutine coroutine)
    {
        Coroutines.Remove(coroutine);
        NewlyAddedCoroutines.Remove(coroutine);
    }

    public void Tick()
    {
        AreCoroutinesBeingUpdated = true;
        for (int i = 0; i < Coroutines.Count; i++)
        {
            var c = Coroutines[i];

            switch (c.YieldInstruction)
            {
                case null: //Run this frame
                    break;

                case WaitForSeconds sec:
                    if (Time.time < c.SecDelayEndTimestamp)
                    {
                        continue;
                    }
                    break;

                case WaitUntil until:
                    if (until.keepWaiting)
                    {
                        continue;
                    }
                    break;

                case WaitWhile @while:
                    if (@while.keepWaiting)
                    {
                        continue;
                    }
                    break;

                default:
                    throw new NotImplementedException($"Unexpected yield instruction: {c.YieldInstruction?.GetType()}");
            }

        coroutineTick:;
            var curCoroutine = c.CoroutineStack.Peek();
            if (!curCoroutine.MoveNext()) //Nested enumerators unwind on the same tick
            {
                if (c.CoroutineStack.Count == 1) //If this is the last enumerator on stack then coroutine is finished
                {
                    Coroutines.RemoveAtSwapBack(i--);
                    continue;
                }

                //Continue running parent enumerator
                c.CoroutineStack.Pop();
                goto coroutineTick;
            }

            switch (curCoroutine.Current)
            {
                case null:
                case WaitUntil:
                case WaitWhile:
                    break; //No special logic

                case WaitForSeconds sec:
                    float delay = (float)Field_WaitForSeconds_Seconds.GetValue(sec);
                    c.SecDelayEndTimestamp = Time.time + delay;
                    break;

                case WaitForEndOfFrame:
                case WaitForFixedUpdate:
                case WaitForSecondsRealtime:
                case WaitForYieldInstruction:
                    throw new Exception($"{c.YieldInstruction.GetType()} is not supported");

                case IEnumerator e: //Start a sub-enumerator. These get evaluated same frame
                    c.CoroutineStack.Push(e);
                    goto coroutineTick;

                default:
                    throw new NotImplementedException($"Unexpected yield instruction: {c.YieldInstruction?.GetType()}");
            }

            c.YieldInstruction = curCoroutine.Current;
            Coroutines[i] = c;
        }
        AreCoroutinesBeingUpdated = false;

        if (NewlyAddedCoroutines.Count > 0)
        {
            Coroutines.AddRange(NewlyAddedCoroutines);
            NewlyAddedCoroutines.Clear();
        }
    }
}