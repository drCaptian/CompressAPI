namespace Compressor;

public class ModifiedLog
{
    public static class Ilog
    {
        private static readonly byte[] table = new byte[65536];

        static Ilog()
        {
            uint x = 14155776;
            for (int i = 2; i < 65536; ++i)
            {
                x += (uint)(774541002 / (i * 2 - 1));
                table[i] = (byte)(x >> 24);
            }
        }

        public static int Compute(ushort x) => table[x];
        
        public static int ComputeLong(uint x)
        {
            if (x >= 0x1000000)
                return 256 + Compute((ushort)(x >> 16));
            else if (x >= 0x10000)
                return 128 + Compute((ushort)(x >> 8));
            else
                return Compute((ushort)x);
        }
    }
}