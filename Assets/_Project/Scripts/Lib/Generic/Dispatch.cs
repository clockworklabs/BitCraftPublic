using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using BitCraft;

public class Dispatch : MonoBehaviour
{
    private static Dispatch _instance;
    private static volatile bool _queued;
    private static List<Action> _backlog = new List<Action>(8);
    private static List<Action> _actions = new List<Action>(8);

    public static void Async(Action action)
    {
        ThreadPool.QueueUserWorkItem(o => action());
    }

    public static void Async(Action<object> action, object state)
    {
        ThreadPool.QueueUserWorkItem(o => action(o), state);
    }

    public static void MainAsync(Action action)
    {
        lock (_backlog)
        {
            _backlog.Add(action);
            _queued = true;
        }
    }

    public static void MainAsyncDelayed(float delaySeconds, Action action)
    {
        MainAsync(() =>
        {
            if (_instance == null)
            {
                _instance = new GameObject("Dispatch").AddComponent<Dispatch>();
            }

            _instance.StartCoroutine(_MainAsyncDelayed(action, delaySeconds));
        });
    }

    public static void MainStartCoroutine(IEnumerator coroutine)
    {
        MainAsync(() =>
        {
            if (_instance == null)
            {
                _instance = new GameObject("Dispatch").AddComponent<Dispatch>();
            }

            _instance.StartCoroutine(coroutine);
        });
    }

    private static IEnumerator _MainAsyncDelayed(Action action, float delaySeconds)
    {
        yield return new WaitForSeconds(delaySeconds);
        MainAsync(action);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (_instance == null)
        {
            _instance = new GameObject("Dispatch").AddComponent<Dispatch>();
            DontDestroyOnLoad(_instance.gameObject);
        }
    }

    private void Update()
    {
        if (_queued)
        {
            lock (_backlog)
            {
                (_actions, _backlog) = (_backlog, _actions);
                _queued = false;
            }

            foreach (var action in _actions)
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    // DAB Note: Commented out
                    //GameInitializer.Shared.Quit();
                }
            }

            _actions.Clear();
        }
    }
}