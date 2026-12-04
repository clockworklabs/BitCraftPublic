using System;
using System.Collections.Generic;
using BitCraft.UI;
using UnityEngine;

// Returning true swallows the input
public delegate bool InputDelegate();

public class GameInputManager : MonoBehaviour
{
    private static GameInputManager _shared;
    protected List<PriorityNode<InputDelegate>> Delegates = new List<PriorityNode<InputDelegate>>();
    private bool _isDelegatesListDirty;

    public static GameInputManager Shared
    {
        get
        {
            if (_shared == null)
            {
                _shared = FindObjectOfType<GameInputManager>();
            }

            return _shared;
        }
    }

    public void Register(InputDelegate deleg, int priority = 1)
    {
        Delegates.Add(new PriorityNode<InputDelegate>(priority, deleg));
        _isDelegatesListDirty = true;
    }

    public void Unregister(InputDelegate deleg)
    {
        var index = Delegates.FindIndex(node =>
        {
            return node.Deleg == deleg;
        });
        if (index == -1)
        {
            return;
        }

        Delegates.RemoveAt(index);
    }

    protected void Awake()
    {
        _shared = this;
        enabled = false;
        PlayerSignInHandler.SignedIn += () => enabled = true;
    }

    protected void Update()
    {
        // If input was captured don't notify
        if (RishInput.HasPointerDown || RishInput.HasKeyboardFocus || RishInput.WasDragging)
        {
            return;
        }

        if (_isDelegatesListDirty)
        {
            Delegates.Sort();
            _isDelegatesListDirty = false;
        }

        for (var i = Delegates.Count - 1; i >= 0; i--)
        {
            var node = Delegates[i];

            var handled = node.Deleg();
            if (handled)
            {
                break;
            }
        }
    }

    protected class PriorityNode<T> : IComparable<PriorityNode<T>>
    {
        public T Deleg;

        public int Priority;

        public PriorityNode(int priority, T deleg)
        {
            Priority = priority;
            Deleg = deleg;
        }

        // Order lowest to highest
        public int CompareTo(PriorityNode<T> other)
        {
            return Priority.CompareTo(other.Priority);
        }
    }
}