using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The purpose of the LightweightTransform is to represent the transformation data in
/// a Transform without the overhead of components and objects.
/// </summary>
public class LightweightTransform
{
    public Vector3 localScale;
    public Vector3 localPosition;
    public Quaternion localRotation;

    public LightweightTransform Parent { get; private set; }
    private bool IsInPool;

    private readonly HashSet<LightweightTransform> _children = new HashSet<LightweightTransform>();

    private static readonly Stack<LightweightTransform> _pool = new Stack<LightweightTransform>(1024);

    private LightweightTransform()
    {
        Reset();
    }

    private void Reset()
    {
        localScale = Vector3.one;
        localPosition = Vector3.zero;
        localRotation = Quaternion.identity;
        Parent = null;
        _children.Clear();
    }

    public void SetParent(LightweightTransform parent)
    {
        if (Parent == parent)
        {
            return;
        }

        Parent?._children.Remove(this);
        Parent = parent;
        if (parent != null && !parent._children.Contains(this))
        {
            parent._children.Add(this);
        }
    }

    public Matrix4x4 GetLocalToWorldMatrix()
    {
        var parentMatrix = Matrix4x4.identity;
        if (Parent != null)
        {
            parentMatrix = Parent.GetLocalToWorldMatrix();
        }

        return parentMatrix * Matrix4x4.TRS(localPosition, localRotation, localScale);
    }

    public void ApplyTo(Transform dest)
    {
        dest.localPosition = localPosition;
        dest.localRotation = localRotation;
        dest.localScale = localScale;
    }

    public void Combine(Transform dest)
    {
        dest.localPosition += localPosition;
        dest.localRotation *= localRotation;
        dest.localScale = Vector3.Scale(dest.localScale, localScale);
    }

    public static LightweightTransform Get()
    {
        if (_pool.Count == 0)
        {
            return new LightweightTransform();
        }

        var result = _pool.Pop();
        result.IsInPool = false;
        return result;
    }

    public static void Release(LightweightTransform t)
    {
        if (t.IsInPool)
        {
            Log.Warning("Transform was already returned to the pool");
            return;
        }

        foreach (var child in t._children)
        {
            Release(child);
        }

        t.Reset();
        t.IsInPool = true;
        _pool.Push(t);
    }
}