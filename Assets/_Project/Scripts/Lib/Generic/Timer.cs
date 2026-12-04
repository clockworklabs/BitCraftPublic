using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Debug = UnityEngine.Debug;

internal class Timer : MonoBehaviour
{
    private static uint _uniqueIntervalId;
    private static uint _uniqueTimeoutId;

    private static uint IntervalId()
    {
        return ++_uniqueIntervalId;
    }

    private static uint TimeoutId()
    {
        return ++_uniqueTimeoutId;
    }

    private static readonly List<TimerData> CallbacksSec = new List<TimerData>();
    private static readonly List<TimerData> CallbacksHundredMs = new List<TimerData>();
    private static readonly List<TimerData> CallbacksFrame = new List<TimerData>();
    private static readonly Dictionary<uint, Coroutine> Timeouts = new Dictionary<uint, Coroutine>();

    private void Awake()
    {
        StartCoroutine(StepSec());
        StartCoroutine(StepHundredMs());
        StartCoroutine(StepFrame());
    }

    private static IEnumerator SetTimeoutCoroutine(float duration, Action cb, uint id)
    {
        yield return new WaitForSeconds(duration);
        cb?.Invoke();
        Timeouts.Remove(id);
    }

    public static void ClearTimeout(uint id)
    {
        Coroutine coroutine;
        if (Timeouts.TryGetValue(id, out coroutine))
        {
            SharedGameObject.Instance.StopCoroutine(coroutine);
            Timeouts.Remove(id);
        }
    }

    public static uint SetTimeout(float duration, Action cb)
    {
        var id = TimeoutId();
        Timeouts[id] = SharedGameObject.Instance.StartCoroutine(SetTimeoutCoroutine(duration, cb, id));
        return id;
    }

    public static uint SetInterval(Interval f, Action cb)
    {
        // Register with no end time (actually register with duration of 24 hours)
        return SetInterval((float)(24 * 60 * 60), f, new TimerCallbacks
        {
            OnTick = _ => cb(),
        });
    }

    public static uint SetInterval(Interval f, TimerCallbacks cb)
    {
        // Register with no end time (actually register with duration of 24 hours)
        return SetInterval((float)(24 * 60 * 60), f, cb);
    }

    public static uint SetInterval(float duration, Interval f, TimerCallbacks cb)
    {
        var endTime = ServerTime.CurrentTime + (int)(duration * 1000);
        return SetInterval(endTime, f, cb);
    }

    public static uint SetInterval(uint startTime, float duration, Interval f, TimerCallbacks cb)
    {
        var endTime = ((long)startTime) * 1000 + ((long)duration) * 1000;
        var currentTime = ServerTime.CurrentTime;
        if (currentTime > endTime)
        {
            cb.OnDone?.Invoke();
            return 0;
        }

        cb.OnTick?.Invoke((float)(endTime - currentTime) / 1000);
        return SetInterval(endTime, f, cb);
    }

    private static uint SetInterval(long endTimeMs, Interval f, TimerCallbacks cb)
    {
        var id = IntervalId();
        var data = new TimerData
        {
            ID = id,
            Cbs = cb,
            EndTime = endTimeMs
        };

        switch (f)
        {
            case Interval.Second:
                CallbacksSec.Add(data);
                break;
            case Interval.HundredMs:
                CallbacksHundredMs.Add(data);
                break;
            case Interval.Frame:
                CallbacksFrame.Add(data);
                break;
        }

        return id;
    }


    public static bool ClearInterval(uint id)
    {
        return Remove(id, CallbacksSec) || Remove(id, CallbacksHundredMs) || Remove(id, CallbacksFrame);
    }

    private static bool Remove(uint id, List<TimerData> timers)
    {
        var idx = -1;
        for (var i = 0; i != timers.Count; ++i)
        {
            if (timers[i].ID == id)
            {
                idx = i;
                break;
            }
        }

        if (idx != -1)
        {
            timers.RemoveAt(idx);
            return true;
        }

        return false;
    }

    private void Notify(List<TimerData> callbacks)
    {
        if (!ServerTime.Initialized)
        {
            return;
        }

        var time = ServerTime.CurrentTime;
        for (var i = 0; i < callbacks.Count; ++i)
        {
            var cb = callbacks[i].Cbs;
            var endTime = callbacks[i].EndTime;
            if (endTime <= time)
            {
                cb.OnDone?.Invoke();
            }
            else
            {
                var timeRemaining = (float)(endTime - time);
                cb.OnTick?.Invoke(timeRemaining / 1000);
            }
        }

        for (var i = callbacks.Count - 1; i >= 0; --i)
        {
            if (callbacks[i].EndTime <= time)
            {
                callbacks.RemoveAt(i);
            }
        }
    }

    private IEnumerator StepSec()
    {
        while (true)
        {
            try
            {
                Notify(CallbacksSec);
            }
            catch (Exception e)
            {
                Debug.LogError($"TimerTick Notify Exception: {e.Message} {e.StackTrace}");
            }
            yield return new WaitForSeconds(1f);
        }
    }

    private IEnumerator StepHundredMs()
    {
        while (true)
        {
            try
            {
                Notify(CallbacksHundredMs);
            }
            catch (Exception e)
            {
                Debug.LogError($"TimerTick Notify Exception: {e.Message} {e.StackTrace}");
            }
            yield return new WaitForSeconds(0.1f);
        }
    }

    private IEnumerator StepFrame()
    {
        while (true)
        {
            try
            {
                Notify(CallbacksFrame);
            }
            catch (Exception e)
            {
                Debug.LogError($"TimerTick Notify Exception: {e.Message} {e.StackTrace}");
            }
            yield return null;
        }
    }
}

public enum Interval
{
    Second,
    HundredMs,
    Frame
}

public struct TimerCallbacks
{
    // OnTick is called with the remaining amount of seconds
    public Action<float> OnTick;
    public Action OnDone;
}

internal struct TimerData
{
    public uint ID;
    public long EndTime;
    public TimerCallbacks Cbs;
    public bool Done;
}