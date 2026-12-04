namespace System.Collections.Generic //Hehe
{
    public interface IUndoRedoEntry
    {
        void Undo();
        void Redo();
    }

    public class UndoRedoCollection<T> where T: IUndoRedoEntry
    {
        public int Capacity { get; private set; }
        public int UndoCount => (CurrentIndex - OldestIndex + 1 + Capacity) % Capacity;
        public int RedoCount => (NewestIndex - CurrentIndex + Capacity) % Capacity;

        private T[] History;
        private int CurrentIndex = -1;
        private int NewestIndex = -1;
        private int OldestIndex = -2;

        public UndoRedoCollection(int capacity)
        {
            Capacity = capacity;
            History = new T[capacity];
        }

        public void Add(T val)
        {
            CurrentIndex = (CurrentIndex + 1) % Capacity;
            NewestIndex = CurrentIndex;
            if (NewestIndex == OldestIndex | OldestIndex < 0)
            {
                OldestIndex = (OldestIndex + 1) % Capacity;
            }
            History[CurrentIndex] = val;
        }

        public void Clear()
        {
            CurrentIndex = -1;
            NewestIndex = -1;
            OldestIndex = -2;
            for (int i = 0; i < Capacity; i++)
            {
                History[i] = default;
            }
        }

        public T PeekUndo()
        {
            if (UndoCount == 0)
            {
                throw new Exception("No elements to undo");
            }
            return History[CurrentIndex];
        }

        public T PeekRedo()
        {
            if (RedoCount == 0)
            {
                throw new Exception("No elements to redo");
            }
            return History[(CurrentIndex + 1) % Capacity];
        }

        public void UpdateLast(T val)
        {
            History[CurrentIndex] = val;
        }

        public void Undo()
        {
            if (!TryUndo())
            {
                throw new Exception("Nothing to undo");
            }
        }

        public void Redo()
        {
            if (!TryRedo())
            {
                throw new Exception("Nothing to redo");
            }
        }

        public bool TryUndo()
        {
            if (UndoCount > 0)
            {
                History[CurrentIndex].Undo();
                CurrentIndex = (CurrentIndex - 1 + Capacity) % Capacity;
                return true;
            }
            return false;
        }

        public bool TryRedo()
        {
            if (RedoCount > 0)
            {
                CurrentIndex = (CurrentIndex + 1) % Capacity;
                History[CurrentIndex].Redo();
                return true;
            }
            return false;
        }
    }
}
