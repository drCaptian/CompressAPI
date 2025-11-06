namespace Compressor;

public class StateMap : IDisposable
{
    private readonly int _size;
    private int _context;
    private readonly uint[] _table;
    private static readonly int[] dt = new int[1024];

    static StateMap()
    {
        for (int i = 0; i < 1024; i++)
        {
            dt[i] = 16384 / (i + i + 3);
        }
    }

    public StateMap(int n = 256)
    {
        _size = n;
        _table = new uint[n];
        for (int i = 0; i < n; i++)
        {
            _table[i] = 1u << 31;
        }
    }

    public void Update(int y, int limit = 255)
    {
        if (_context < 0 || _context >= _size)
        {
            throw new ArgumentException("Invalid context");
        }
        uint tval = _table[_context];
        int n = (int)(tval & 1023);
        int p = (int)(tval >> 10);
            
        if (n < limit) 
            n++;
        else
            n = limit;
                
        _table[_context] = (tval & 0xFFFFFC00u) | (uint)n;
        int error = (y << 22) - p;
        _table[_context] += (uint)(((error >> 3) * dt[n]) & 0xFFFFFC00);
    }

    public int Predict(int cx)
    {
        if (cx < 0 || cx >= _size)
            throw new ArgumentException("Invalid context");
        _context = cx;
        return (int)(_table[cx] >> 20);
    }

    public void Dispose()
    { }
}