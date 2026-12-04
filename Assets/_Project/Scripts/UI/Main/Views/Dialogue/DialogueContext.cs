using System;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public enum DialogueSource
    {
        Unknown,
        Wisp,
        Heimlich,
        Twins,
        Rumbagh,
        Brico,
        Svim,
        Slayer,
        Tamer
    }

    public partial class DialogueContext : RishElement<DialogueContextProps, DialogueContextState>, IMountingListener
    {
        public static event Action<DialogueSource> OnShow;
        public static event Action<DialogueProps> OnNext;
        public static event Action<DialogueSource> OnHide;

        private static SapStem<DialogueProps> OnEnqueueStem { get; } = new();
        private static SapStem<ulong> OnCancelStem { get; } = new();

        void IMountingListener.ElementDidMount()
        {
            OnEnqueueStem.Targets.Add(Sappy.OnEnqueued);
            OnCancelStem.Targets.Add(Sappy.OnCanceled);
        }
        void IMountingListener.ElementWillUnmount()
        {
            OnEnqueueStem.Targets.Remove(Sappy.OnEnqueued);
            OnCancelStem.Targets.Remove(Sappy.OnCanceled);

            RishOnShow(false);
        }

        protected override Element Render()
        {
            if (State.queue.Count <= 0) return Element.Null;
            var dialogueProps = State.queue[0];
            return Dialogue.Create(key: dialogueProps.id, props: dialogueProps);
        }

        [SapTarget]
        private void OnEnqueued(DialogueProps props)
        {
            using (ManagedContext.New())
            {
                var queue = new RishList<DialogueProps>();
                var added = false;
                var mustAdd = false;
                foreach (var other in State.queue)
                {
                    if (other.id == props.id)
                    {
                        mustAdd = true;
                    }
                    else if (mustAdd && !added)
                    {
                        queue.Add(props);
                        added = true;
                        mustAdd = false;
                    }
                    queue.Add(other);
                }
                if (!added)
                {
                    queue.Add(props);
                }
                SetQueue(queue);
            }
        }

        [SapTarget]
        private void OnCanceled(ulong id)
        {
            using (ManagedContext.New())
            {
                var queue = new RishList<DialogueProps>();
                foreach (var other in State.queue)
                {
                    if (other.id == id) continue;
                    queue.Add(other);
                }
                SetQueue(queue);
            }
        }

        public void DismissDialogue()
        {
            using (ManagedContext.New())
            {
                var queue = new RishList<DialogueProps>();
                for (int i = 1, n = State.queue.Count; i < n; i++)
                {
                    queue.Add(State.queue[i]);
                }
                SetQueue(queue);
            }
        }

        private void SetQueue(RishList<DialogueProps> queue)
        {
            if (State.queue.Count <= 0 && queue.Count > 0)
            {
                OnShow?.Invoke(queue[0].speaker);
            }
            else if (State.queue.Count > 0)
            {
                if (queue.Count > 0)
                {
                    OnNext?.Invoke(queue[0]);
                }
                else
                {
                    OnHide?.Invoke(State.queue[0].speaker);
                }
            }
            RishSetQueue(queue);
            Props.onShow?.Invoke(queue.Count > 0);
        }

        public static void Enqueue(DialogueProps props) => OnEnqueueStem.Send(props);
        public static void Cancel(ulong id) => OnCancelStem.Send(id);
    }

    [RishValueType]
    public struct DialogueContextProps
    {
        [IgnoreComparison]
        public Action<bool> onShow;
    }

    [RishValueType]
    public struct DialogueContextState
    {
        public RishList<DialogueProps> queue;
    }
}