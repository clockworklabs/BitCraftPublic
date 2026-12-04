using System;
using System.Runtime.InteropServices;
using System.Threading;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

//https://docs.unity3d.com/Packages/com.unity.jobs@0.11/manual/custom_job_types.html#custom-nativecontainers
/// <summary>
/// Similar to Unity.Collections.NativeList, but can be written to from jobs. Allows random reads and writes.
/// !!! This is NOT an improvement of NativeList - there are tradeoffs. Use NativeList if you don't need a dynamic writeable collection !!!
/// Use NativeUnrestrictedList in managed code and NativeUnrestrictedList.Concurrent in jobs
/// </summary>
/// <typeparam name="T"></typeparam>
[NativeContainer, StructLayout(LayoutKind.Sequential)]
unsafe public struct NativeUnrestrictedList<T> where T : unmanaged
{
    [NativeDisableUnsafePtrRestriction]
    int* m_Metadata;
    [NativeDisableUnsafePtrRestriction]
    readonly int* m_Count;
    [NativeDisableUnsafePtrRestriction]
    readonly int* m_Capacity;
    [NativeDisableUnsafePtrRestriction]
    T* m_Array;

#if ENABLE_UNITY_COLLECTIONS_CHECKS
    AtomicSafetyHandle m_Safety;
    [NativeSetClassTypeToNullOnSchedule]
    DisposeSentinel m_DisposeSentinel;
#endif

    Allocator m_AllocatorLabel;

    public NativeUnrestrictedList(int length, Allocator label)
    {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        if (!UnsafeUtility.IsBlittable<T>())
            throw new ArgumentException(string.Format("{0} used in NativeUnrestrictedList<{0}> must be blittable", typeof(T)));
#endif
        m_AllocatorLabel = label;

        m_Metadata = (int*)UnsafeUtility.Malloc(UnsafeUtility.SizeOf<int>() * 2, 4, label);
        m_Count = m_Metadata;
        m_Capacity = m_Metadata + 1;
        m_Array = (T*)UnsafeUtility.Malloc(UnsafeUtility.SizeOf<T>() * length, UnsafeUtility.AlignOf<T>(), label);

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        DisposeSentinel.Create(out m_Safety, out m_DisposeSentinel, 0, label);
#endif
        Count = 0;
        *m_Capacity = length;
    }

    public void Add(T value)
    {
        if (Count == Capacity)
        {
            throw new Exception("Growing NativeUnrestrictedList is not currently implemented. Consider allocating it with bigger capacity");
        }

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif

        int index = (*m_Count)++;
        m_Array[index] = value;
    }

    public void Clear()
    {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif

        *m_Count = 0;
    }

    public int Count
    {
        get
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            return *m_Count;
        }
        set
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            *m_Count = value;
        }
    }

    public int Capacity
    {
        get
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            return *m_Capacity;
        }
    }

    public T this[int index]
    {
        get
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckReadAndThrow(m_Safety);
#endif
            if (index < 0 || index >= Count)
            {
                throw new IndexOutOfRangeException();
            }
            return *(m_Array + index);
        }
        set
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            if (index < 0 || index > Count)
            {
                throw new IndexOutOfRangeException();
            }
            *(m_Array + index) = value;
        }
    }

    public bool IsCreated
    {
        get { return m_Count != null; }
    }

    public void Dispose()
    {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
        DisposeSentinel.Dispose(ref m_Safety, ref m_DisposeSentinel);
#endif

        UnsafeUtility.Free(m_Metadata, m_AllocatorLabel);
        UnsafeUtility.Free(m_Array, m_AllocatorLabel);
        m_Metadata = null;
        m_Array = null;
    }



    [NativeContainer, NativeContainerIsAtomicWriteOnly]
    unsafe public struct Concurrent
    {
        [NativeDisableUnsafePtrRestriction]
        int* m_Count;
        [NativeDisableUnsafePtrRestriction]
        T* m_Array;

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        AtomicSafetyHandle m_Safety;
#endif

        public static implicit operator Concurrent(NativeUnrestrictedList<T> cnt)
        {
            Concurrent concurrent;
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(cnt.m_Safety);
            concurrent.m_Safety = cnt.m_Safety;
            AtomicSafetyHandle.UseSecondaryVersion(ref concurrent.m_Safety);
#endif

            concurrent.m_Count = cnt.m_Count;
            concurrent.m_Array = cnt.m_Array;
            return concurrent;
        }

        public void Add(T value)
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            int index = Interlocked.Increment(ref *m_Count) - 1;
            m_Array[index] = value;
        }

        public void Clear()
        {
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.CheckWriteAndThrow(m_Safety);
#endif
            Interlocked.Exchange(ref *m_Count, 0);
        }
    }
}