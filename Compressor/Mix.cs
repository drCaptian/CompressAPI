namespace Compressor;

public class Mix : IDisposable
{
    private readonly int _size;
    protected readonly int[] _weights;
    private int _input1, _input2;
    private int _context;
    private int _prediction;

    public Mix(int n = 512)
    {
        _size = n;
        _weights = new int[n * 2];
        for (int i = 0; i < n * 2; i++)
            _weights[i] = 1 << 23;
    }

    public virtual int Predict(int p1, int p2, int cx)
    {
        if (cx < 0 || cx >= _size)
        {
            throw new ArgumentException("Invalid context");
        }
        _context = cx * 2;
        _input1 = p1;
        _input2 = p2;
        _prediction = (_input1 * (_weights[_context] >> 16) + _input2 * (_weights[_context + 1] >> 16) + 128) >> 8;
        
        return _prediction;
    }

    public virtual void Update(int y)
    {
        if (y != 0 && y != 1)
        {
            throw new ArgumentException("y must be 0 or 1");
        }
                
        int error = ((y << 12) - Squash.Compute(_prediction));
        if ((_weights[_context] & 3) < 3)
        {
            error *= 4 - (++_weights[_context] & 3);
        }
                
        error = (error + 8) >> 4;
        _weights[_context] += (_input1 * error) & -4;
        _weights[_context + 1] += _input2 * error;
    }

    public void Dispose()
    { }
}