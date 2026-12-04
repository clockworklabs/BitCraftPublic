using System;
using System.Collections;
using UnityEngine;

namespace HexGridUtil
{
    public static class TimerUtilities
    {
        public static void PerformDelayedAction(MonoBehaviour caller, Action action, float delayedSeconds)
        {
            caller.StartCoroutine(ActionCoroutine(action, delayedSeconds));
        }

        private static IEnumerator ActionCoroutine(Action action, float delayedSeconds)
        {
            yield return new WaitForSeconds(delayedSeconds);

            action?.Invoke();
        }

        public static void PerformDelayedActionByFrames(MonoBehaviour caller, Action action, int frameCounts)
        {
            caller.StartCoroutine(ActionCoroutineByFrames(action, frameCounts));
        }

        private static IEnumerator ActionCoroutineByFrames(Action action, int frameCounts)
        {
            for (int i = 0; i < frameCounts; i++)
                yield return null;

            action?.Invoke();
        }
    }
}