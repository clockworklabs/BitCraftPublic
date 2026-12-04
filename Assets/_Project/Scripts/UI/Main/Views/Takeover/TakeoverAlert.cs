using System;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class TakeoverAlert : RishElement<TakeoverAlertProps, TakeoverAlertState>, IMountingListener
    {
        void IMountingListener.ElementDidMount()
        {
            UIState.OnTakeover += Enqueue;

            var root = GetFirstAncestorOfType<App.Root>();
            if (root?.FetchRecoveryMessage(out var title, out var message) ?? false)
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = title,
                        message = message,
                        submitText = "Okay",
                        submitAction = App.ResetRestartCount
                    });
                }
            }
        }
        void IMountingListener.ElementWillUnmount()
        {
            UIState.OnTakeover -= Enqueue;
        }

        protected override Element Render()
        {
            if (!Peek(out var takeover) || (!takeover.critical && Props.criticalOnly)) return Element.Null;

            return Content.Create(
                title: takeover.title,
                content: takeover.content,
                showSubmit: takeover.showSubmit,
                submitText: takeover.submitText,
                cancelText: takeover.cancelText,
                showCancel: takeover.showCancel,
                irreversible: takeover.irreversible,
                submitAction: Sappy.Submit,
                cancelAction: Sappy.Cancel);
        }

        [SapTarget]
        private void Submit()
        {
            if (!Peek(out var takeover)) return;

            takeover.submitAction?.Invoke();

            Dequeue();
        }

        [SapTarget]
        private void Cancel()
        {
            if (!Peek(out var takeover)) return;

            takeover.cancelAction?.Invoke();

            Dequeue();
        }

        private bool Peek(out Takeover takeover)
        {
            if (State.queue.Count <= 0)
            {
                takeover = default;
                return false;
            }

            takeover = State.queue[0];
            return true;
        }

        private void Enqueue(Takeover takeover)
        {
            using (ManagedContext.New(true))
            {
                RishList<Takeover> queue;
                if (takeover.critical)
                {
                    queue = new RishList<Takeover>();
                    var added = false;
                    foreach (var other in State.queue)
                    {
                        if (!added && !other.critical)
                        {
                            queue.Add(takeover);
                            added = true;
                        }

                        queue.Add(other);
                    }

                    if (!added)
                    {
                        queue.Add(takeover);
                    }
                }
                else
                {
                    queue = new RishList<Takeover> { State.queue, takeover };
                }

                SetQueue(queue);
            }
        }
        public void Dequeue()
        {
            using (ManagedContext.New(true))
            {
                var queue = new RishList<Takeover>();
                for (int i = 1, n = State.queue.Count; i < n; i++)
                {
                    queue.Add(State.queue[i]);
                }

                SetQueue(queue);
            }
        }
        public void DequeueAll() => SetQueue(RishList<Takeover>.Null);
    }

    public struct SimpleTakeover
    {
        public bool critical;
        public ClassName className;
        public RishString title;
        public RishString message;

        public RishString submitText;
        public bool showCancel;
        public RishString cancelText;

        public Action submitAction;
        public Action cancelAction;

        public bool irreversible;

        [RequiresManagedContext]
        public static implicit operator Takeover(SimpleTakeover simple) => new()
        {
            critical = simple.critical,
            title = simple.title,
            content = P.Create(
                className: simple.className.IsValid ? simple.className : "text-center",
                text: simple.message,
                enableRichText: true,
                parseEscapeSequences: true),
            showSubmit = true,
            submitText = simple.submitText,
            showCancel = simple.showCancel,
            cancelText = simple.cancelText,
            submitAction = simple.submitAction,
            cancelAction = simple.cancelAction,
            irreversible = simple.irreversible
        };
    }

    [RishValueType]
    public struct Takeover
    {
        public bool critical;
        public RishString className;

        public RishString title;
        public Element content;

        public bool showSubmit;
        public RishString submitText;
        public bool showCancel;
        public RishString cancelText;

        public Action submitAction;
        public Action cancelAction;

        public bool irreversible;
    }

    [RishValueType]
    public struct TakeoverAlertProps
    {
        public bool criticalOnly;
    }

    [RishValueType]
    public struct TakeoverAlertState
    {
        public RishList<Takeover> queue;
    }
}