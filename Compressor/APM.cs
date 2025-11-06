namespace Compressor;

public class APM : Mix
{
    public APM(int n) : base(n)
    {
        for (int i = 0; i < n; i++)
            _weights[i * 2] = 0;
    }
}