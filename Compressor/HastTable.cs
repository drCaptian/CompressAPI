namespace Compressor;

public class HashTable<T> : IDisposable where T : struct
{
    private readonly byte[] _data;
    private readonly int _elementSize;
    private readonly int _tableSize;
    private readonly int _elementsCount;

    public HashTable(int elementSize, int tableSize)
    {
        this._elementSize = elementSize;
        this._tableSize = tableSize;
        this._elementsCount = tableSize / elementSize;
        _data = new byte[tableSize + 64];
            
        int offset = 64 - (int)((long)_data.GetHashCode() & 63);
        if (offset < 0) offset += 64;
    }

    public Span<byte> Get(uint index)
    {
        index = Hash(index);
        byte check = (byte)(index >> 24);
        uint pos = (index * (uint)_elementSize) & (uint)(_tableSize - _elementSize);
            
        return new Span<byte>(_data, (int)pos, _elementSize);
    }

    private uint Hash(uint x)
    {
        x *= 123456791;
        x = (x << 16) | (x >> 16);
        x *= 234567891;
        return x;
    }

    public void Dispose()
    {
        int usedCount = 0;
        for (int i = 0; i < _tableSize; i += _elementSize)
        {
            if (_data[i] != 0) usedCount++;
        }
            
        double utilization = 100.0 * usedCount * _elementSize / _tableSize;
        Console.WriteLine($"HashTable<{_elementSize}> {utilization:F4}% full of {_tableSize >> 10} KiB");
    }
}