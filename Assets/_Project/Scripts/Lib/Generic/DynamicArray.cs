using System;
using System.Collections.Generic;
using Unity.Collections;

namespace BitCraft
{
    public class DynamicArray<T>
    {
        private const int ChangeTrackingBlockSize = 32;

        public T[] Items => _items;
        public int Capacity => _items.Length;
        public int Count { get; private set; }
        public bool HasResized { get; private set; }
        public bool HasChanged { get; private set; }

        private readonly int _initialCapacity;
        private readonly List<int> _indicesToRecycle;
        private T[] _items;
        private int _highestOccupiedIndex;
        private bool[] _changedBlocks;
        private int _firstChangedBlock = int.MaxValue;
        private int _lastChangedBlock = -1;
        private bool _allItemsChanged;

        #region Constructor

        /// <summary>
        /// An array that doubles in size whenever the count reaches the capacity and shrinks to half the size whenever the count reaches 1/4th of the capacity.
        /// It doesn't shift any elements but will instead allow for fragmentation by keeping track of removed indices and recycling them when a new element is added.  
        /// </summary>
        /// <param name="capacity"></param>
        public DynamicArray(int capacity = 4)
        {
            _initialCapacity = capacity;
            _indicesToRecycle = new List<int>(capacity);
            _items = new T[capacity];
            _changedBlocks = new bool[ChangeTrackingBlockCount];

            HasResized = true;
        }

        #endregion

        #region Private Methods

        private void GrowIfNeeded()
        {
            if (Count < Capacity)
            {
                return;
            }

            var newCapacity = Capacity * 2;

            Array.Resize(ref _items, newCapacity);
            _indicesToRecycle.Capacity = newCapacity;
            HasResized = true;
        }

        private int AddToArray(T item)
        {
            var index = GetNextAvailableIndex();

            _items[index] = item;
            _highestOccupiedIndex = index > _highestOccupiedIndex ? index : _highestOccupiedIndex;
            Count++;
            MarkChanged(index);

            return index;
        }

        private int GetNextAvailableIndex()
        {
            if (_indicesToRecycle.Count == 0)
            {
                return Count;
            }

            var recycledIndex = _indicesToRecycle[^1];
            _indicesToRecycle.RemoveAt(_indicesToRecycle.Count - 1);

            return recycledIndex;
        }

        private void RemoveFromArray(int index)
        {
            _items[index] = default;
            _indicesToRecycle.Add(index);
            Count--;
            MarkChanged(index);
            if (index == _highestOccupiedIndex)
            {
                UpdateHighestOccupiedIndexWhenRemoved();
            }
        }

        private void ShrinkIfNeeded()
        {
            var newCapacity = Capacity / 2;

            if (_highestOccupiedIndex >= Capacity / 4 || newCapacity <= _initialCapacity)
            {
                return;
            }

            Array.Resize(ref _items, newCapacity);
            for (int i = 0; i < _indicesToRecycle.Count; i++)
            {
                if (_indicesToRecycle[i] >= newCapacity)
                {
                    _indicesToRecycle.RemoveAtSwapBack(i);
                    i--;
                }
            }
            _indicesToRecycle.Capacity = newCapacity;
            HasResized = true;
        }

        private void UpdateHighestOccupiedIndexWhenRemoved()
        {
            if (!EqualityComparer<T>.Default.Equals(_items[_highestOccupiedIndex], default))
            {
                return;
            }

            for (var i = _highestOccupiedIndex - 1; i >= 0; i--)
            {
                if (EqualityComparer<T>.Default.Equals(_items[i], default))
                {
                    continue;
                }

                _highestOccupiedIndex = i;
                return;
            }
        }

        private int ChangeTrackingBlockCount => (Capacity + ChangeTrackingBlockSize - 1) / ChangeTrackingBlockSize;

        private void MarkChanged(int index)
        {
            HasChanged = true;
            if (HasResized || _allItemsChanged)
            {
                return;
            }

            var block = index / ChangeTrackingBlockSize;
            _changedBlocks[block] = true;
            _firstChangedBlock = Math.Min(_firstChangedBlock, block);
            _lastChangedBlock = Math.Max(_lastChangedBlock, block);
        }

        #endregion

        #region Public Methods

        public int Add(T item)
        {
            GrowIfNeeded();
            var index = AddToArray(item);

            return index;
        }

        public bool RemoveAt(int index)
        {
            if (index < 0)
            {
                return false;
            }

            RemoveFromArray(index);
            ShrinkIfNeeded();

            return true;
        }

        public void SetAt(int index, T value)
        {
            _items[index] = value;
            MarkChanged(index);
        }

        public void Clear()
        {
            _items = new T[_initialCapacity];
            Count = 0;
            _indicesToRecycle.Clear();
            _highestOccupiedIndex = 0;
            HasResized = true;
            HasChanged = true;
        }

        public void MarkAllChanged()
        {
            _allItemsChanged = true;
            HasChanged = true;
        }

        /// <summary>
        /// Collects adjacent changed blocks. Returns false when the changes require a full copy.
        /// </summary>
        public bool TryGetChangedRanges(Span<(int Start, int Count)> ranges, out int rangeCount)
        {
            rangeCount = 0;
            if (HasResized || _allItemsChanged)
            {
                return false;
            }

            for (var block = _firstChangedBlock; block <= _lastChangedBlock; block++)
            {
                if (!_changedBlocks[block])
                {
                    continue;
                }

                if (rangeCount == ranges.Length)
                {
                    return false;
                }

                var start = block * ChangeTrackingBlockSize;
                while (block < _lastChangedBlock && _changedBlocks[block + 1])
                {
                    block++;
                }

                var end = Math.Min((block + 1) * ChangeTrackingBlockSize, Capacity);
                ranges[rangeCount++] = (start, end - start);
            }

            return true;
        }

        public void ResetChangeFlags()
        {
            if (_changedBlocks.Length != ChangeTrackingBlockCount)
            {
                _changedBlocks = new bool[ChangeTrackingBlockCount];
            }
            else if (_lastChangedBlock >= 0)
            {
                Array.Clear(_changedBlocks, _firstChangedBlock, _lastChangedBlock - _firstChangedBlock + 1);
            }

            _firstChangedBlock = int.MaxValue;
            _lastChangedBlock = -1;
            _allItemsChanged = false;
            HasResized = false;
            HasChanged = false;
        }

        #endregion
    }
}
