using BitCraft;

public class DenseHexCoordinateIndex<T>
{
    private int _height;
    private readonly T[] _values;
    private readonly int _width;
    private readonly int _x;
    private readonly int _z;

    public DenseHexCoordinateIndex(int x, int z, int width, int height)
    {
        _x = x;
        _z = z;
        _width = width;
        _height = height;
        _values = new T[(height - z) * (width - x)];
    }

    public T this[HexCoordinates key]
    {
        get => Get(key);
        set => Add(key, value);
    }

    public void Add(HexCoordinates key, T value)
    {
        var offset = key.ToOffsetCoordinates();
        var index = (offset.Z - _z) * _width + (offset.X - _x);
        _values[index] = value;
    }

    public T Get(HexCoordinates key)
    {
        var offset = key.ToOffsetCoordinates();
        var index = (offset.Z - _z) * _width + (offset.X - _x);
        if (index < 0 || index >= _values.Length)
        {
            return default;
        }

        return _values[index];
    }

    public bool TryGetValue(HexCoordinates key, out T value)
    {
        var v = Get(key);
        value = v;
        if (v == null)
        {
            return false;
        }

        return true;
    }
}