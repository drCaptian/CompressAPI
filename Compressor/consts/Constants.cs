namespace Compressor.consts;

public static class Constants
{
    public const int minMatchLength = 12;
    public const int bufferSize = 0x20000;
    public const int blockSize = 0x100000;
    public const int maxFilenameLength = 1023;

    public static readonly int[] MemorySizes =
    {
        1 << 23, 
        1 << 24, 
        1 << 25, 
        1 << 26, 
        1 << 27, 
        1 << 28, 
        1 << 29, 
        1 << 30, 
        1 << 31 
    };
    public static int GetMemorySize(int level)
    {
        if (level < 1 || level > 9) level = 7; 
        return 1 << (level + 22); 
    }

}