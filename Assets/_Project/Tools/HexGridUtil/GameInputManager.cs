using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace HexGridUtil
{
    // Returning true swallows the input
    public delegate bool InputDelegate();

    public class GameInputManager : MonoBehaviour
    {

        protected static GameInputManager _shared = null;
        protected List<PriorityNode<InputDelegate>> delegates = new List<PriorityNode<InputDelegate>>();

        public static GameInputManager shared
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

        public static bool IsInputFieldActive()
        {
            if (EventSystem.current.currentSelectedGameObject != null)
            {
                UnityEngine.UI.InputField inputField = EventSystem
                    .current
                    .currentSelectedGameObject
                    .GetComponent<UnityEngine.UI.InputField>();
                if (inputField != null)
                {
                    return true;
                }
                TMPro.TMP_InputField inputField2 = EventSystem
                    .current
                    .currentSelectedGameObject
                    .GetComponent<TMPro.TMP_InputField>();
                if (inputField2 != null)
                {
                    return true;
                }
            }
            return false;
        }

        public void Register(InputDelegate deleg, int priority = 1)
        {
            delegates.Add(new PriorityNode<InputDelegate>(priority, deleg));
            delegates.Sort();
        }

        public void Unregister(InputDelegate deleg)
        {
            var index = delegates.FindIndex(node =>
            {
                return node.deleg == deleg;
            });
            if (index == -1)
            {
                return;
            }
            delegates.RemoveAt(index);
        }

        protected void Awake()
        {
            _shared = this;
        }

        protected void Update()
        {
            if (Input.touchCount > 0)
            {
                foreach (var touch in Input.touches)
                {
                    if (EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    {
                        return;
                    }
                }
            }
            if (IsInputFieldActive())
            {
                return;
            }
            var immutableDelegates = new List<PriorityNode<InputDelegate>>(delegates);
            foreach (var node in immutableDelegates)
            {
                var handled = node.deleg();
                if (handled)
                {
                    break;
                }
            }
        }

        protected class PriorityNode<T> : System.IComparable<PriorityNode<T>>
        {

            public int priority;
            public T deleg;

            public PriorityNode(int priority, T deleg)
            {
                this.priority = priority;
                this.deleg = deleg;
            }

            // Order highest to lowest
            public int CompareTo(PriorityNode<T> other)
            {
                return -priority.CompareTo(other.priority);
            }

        }

    }

}