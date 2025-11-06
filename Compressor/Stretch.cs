namespace Compressor
{
    public static class Stretch
    {
        private static readonly short[] table = new short[4096];

        static Stretch()
        {
            int probabilityVar = 0;
            for (int x = -2047; x <= 2047; ++x)
            {
                int i = Squash.Compute(x);
                for (int j = probabilityVar; j <= i; ++j)
                {
                    table[j] = (short)x;
                }
                probabilityVar = i + 1;
            }
            table[4095] = 2047;
        }

        public static int Compute(int p)
        {
            if (p < 0 || p >= 4096) 
                throw new ArgumentException("p must be between 0 and 4095");
            return table[p];
        }
    }
}