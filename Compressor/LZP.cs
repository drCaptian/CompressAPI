using Compressor.consts;

namespace Compressor;

public class LZP : IDisposable
{
    private readonly int bufferSize;
    private readonly int hashTableSize;
    private readonly byte[] buffer;
    private readonly uint[] hashTable;
    private int matchPosition;
    private int matchLength;
    private int bufferPosition;
    private uint contextHash;
    private uint hash1;
    private uint hash2;
    private readonly StateMap stateMap;
    private readonly APM apm1, apm2, apm3;
    private int literalCount, matchCount;
    public uint Word0 { get; private set; }
    public uint Word1 { get; private set; }

    public LZP(int memory)
    {
        bufferSize = memory / 8;
        hashTableSize = memory / 32;
        buffer = new byte[bufferSize];
        hashTable = new uint[hashTableSize];
        stateMap = new StateMap(0x200);
        apm1 = new APM(0x10000);
        apm2 = new APM(0x40000);
        apm3 = new APM(0x100000);

        matchPosition = -1;
        matchLength = 0;
        bufferPosition = 0;
    }

    public int PredictByte()
    {
        return matchLength >= Constants.minMatchLength ? buffer[matchPosition & (bufferSize - 1)] : -1;
    }

    public int GetContext(int offset)
    {
        if (offset <= 0) throw new ArgumentException("Offset must be positive");
        return buffer[(bufferPosition - offset) & (bufferSize - 1)];
    }

    public uint Context4 => hash2;
    public uint Context8 => hash1;

    public int GetProbability()
    {
        if (matchLength < Constants.minMatchLength) return 0;

        int context = matchLength;
        if (matchLength > 28)
            context = 28 + (matchLength >= 32 ? 1 : 0) +
                      (matchLength >= 64 ? 1 : 0) + (matchLength >= 128 ? 1 : 0);

        int predictedByte = PredictByte();
        if (predictedByte == -1) return 0;

        int probability = stateMap.Predict(context);
        int stretched = Stretch.Compute(probability);

        stretched = apm1.Predict(2048, stretched * 2, (int)((hash2 * 256 + predictedByte) & 0xFFFF));
        stretched = (stretched * 3 + probability) >> 2;

        stretched = apm2.Predict(2048, stretched * 2, (int)((hash1 * (11 << 6) + predictedByte) & 0x3FFFF));
        stretched = (stretched * 3 + probability) >> 2;

        stretched = apm3.Predict(2048, stretched * 2, (int)((hash1 * (7 << 4) + predictedByte) & 0xFFFFF));
        stretched = (stretched * 3 + probability) >> 2;

        return Squash.Compute(stretched);
    }

    public void Update(int byteValue)
    {
        int predicted = PredictByte();
        bool correctPrediction = predicted == byteValue;

        hash1 = hash1 * (3u << 4) + (uint)byteValue + 1;
        hash2 = (hash2 << 8) | (uint)byteValue;
        contextHash = (contextHash * (5u << 2) + (uint)byteValue + 1) % (uint)hashTableSize;

        if (matchLength >= Constants.minMatchLength)
        {
            int y = correctPrediction ? 1 : 0;
            stateMap.Update(y);
            apm1.Update(y);
            apm2.Update(y);
            apm3.Update(y);
        }

        if (char.IsLetter((char)byteValue))
            Word0 = Word0 * (29u << 2) + char.ToLower((char)byteValue);
        else if (Word0 != 0)
        {
            Word1 = Word0;
            Word0 = 0;
        }

        buffer[bufferPosition & (bufferSize - 1)] = (byte)byteValue;
        bufferPosition++;

        if (correctPrediction)
        {
            matchLength++;
            matchPosition++;
            matchCount++;
        }
        else
        {
            literalCount++;
            matchLength = 1;
            matchPosition = (int)hashTable[contextHash];

            if ((matchPosition ^ bufferPosition) == 0)
                matchPosition--;

            while (matchLength <= 128 &&
                   GetContext(matchLength) == buffer[(matchPosition - matchLength) & (bufferSize - 1)])
            {
                matchLength++;
            }

            matchLength--;
        }

        hashTable[contextHash] = (uint)bufferPosition;
    }

    public void Dispose()
    {
        int usedHashEntries = 0;
        foreach (uint entry in hashTable)
            if (entry != 0)
                usedHashEntries++;

        double hashUtilization = 100.0 * usedHashEntries / hashTableSize;
        double bufferUtilization = 100.0 * Math.Min(bufferPosition, bufferSize) / bufferSize;
        double matchRatio = literalCount + matchCount > 0 ? 100.0 * matchCount / (literalCount + matchCount) : 0;

        Console.WriteLine($"LZP hash table {hashUtilization:F4}% full of {hashTableSize >> 10} KiB");
        Console.WriteLine($"LZP buffer {bufferUtilization:F4}% full of {bufferSize >> 10} KiB");
        Console.WriteLine($"LZP {literalCount} literals, {matchCount} matches ({matchRatio:F4}% matched)");

        stateMap.Dispose();
        apm1.Dispose();
        apm2.Dispose();
        apm3.Dispose();
    }
}