using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public struct FUtil
{
    private static readonly Dictionary<uint, Coroutine> Debounced = new Dictionary<uint, Coroutine>();
    private static uint _debounceId;

    private static uint DebounceId()
    {
        return ++_debounceId;
    }

    private static IEnumerator Timeout(float wait, Action f)
    {
        yield return new WaitForSeconds(wait / 1000.0f);
        f();
    }

    // Debounce an Action f.
    // Returns a new Action which when called will start a timer and call the original function f
    // after waitMs has passed. If the returned action is called again before the timer ends, the
    // timer is restarted.

    public static Action Debounce(Action f, float waitMs)
    {
        var id = DebounceId();
        return () =>
        {
            if (SharedGameObject.Instance == null)
            {
                return;
            }

            if (Debounced.TryGetValue(id, out var coroutine))
            {
                SharedGameObject.Instance.StopCoroutine(coroutine);
            }

            Debounced[id] = SharedGameObject.Instance.StartCoroutine(Timeout(waitMs, () =>
            {
                f();
                Debounced.Remove(id);
            }));
        };
    }

    public static Action<T> Debounce<T>(Action<T> f, float waitMs)
    {
        var id = DebounceId();
        return value =>
        {
            if (SharedGameObject.Instance == null)
            {
                return;
            }

            if (Debounced.TryGetValue(id, out var coroutine))
            {
                SharedGameObject.Instance.StopCoroutine(coroutine);
            }

            Debounced[id] = SharedGameObject.Instance.StartCoroutine(Timeout(waitMs, () =>
            {
                f(value);
                Debounced.Remove(id);
            }));
        };
    }
}