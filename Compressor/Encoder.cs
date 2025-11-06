using Compressor.consts;

namespace Compressor
{
    public class Encoder : IDisposable
    {
        private readonly ModeSet _mode;
        private readonly Stream _archive;
        private uint _low;
        private uint _high;
        private uint _code;
        private readonly byte[] _outputBuffer;
        private int _outputPosition;
        private int _uncompressedSize;
        private int _compressedSize;
        private long _totalUncompressed;
        private long _totalCompressed;

        public Encoder(ModeSet mode, Stream archiveStream)
        {
            this._mode = mode;
            this._archive = archiveStream;
            _low = 0;
            _high = 0xFFFFFFFF;
            _outputBuffer = new byte[Constants.bufferSize];
            _outputPosition = 0;
            _uncompressedSize = 0;
            _compressedSize = 0;

            if (mode == ModeSet.Decompress)
            {
                _code = 0;
                for (int i = 0; i < 4; i++)
                {
                    int b = archiveStream.ReadByte();
                    if (b == -1) throw new EndOfStreamException();
                    _code = (_code << 8) | (uint)b;
                }
                _compressedSize = 4;
            }
        }

        public int Encode(int probability, int bit)
        {
            return CodeBit(probability, bit);
        }

        public int Decode(int probability)
        {
            return CodeBit(probability);
        }

        private int CodeBit(int probability, int bit = -1)
        {
            uint range = _high - _low;
            
            uint mid = _low + ((range >> 12) * (uint)probability) + 
                      (((range & 0xFFF) * (uint)probability) >> 12);
            
            int y;
            if (_mode == ModeSet.Decompress)
            {
                y = _code <= mid ? 1 : 0;
            }
            else
            {
                y = bit;
                if (y != 0 && y != 1)
                    throw new ArgumentException("Bit must be 0 or 1");
            }

            if (y == 1)
            {
                _high = mid;
            }
            else
            {
                _low = mid + 1;
            }

            while ((_low ^ _high) < 0x01000000)
            {
                if (_mode == ModeSet.Compress)
                {
                    _outputBuffer[_outputPosition++] = (byte)(_high >> 24);
                    if (_outputPosition >= _outputBuffer.Length - 256)
                        FlushBuffer();
                }
                
                _low <<= 8;
                _high = (_high << 8) | 0xFF;
                
                if (_mode == ModeSet.Decompress)
                {
                    int nextByte = _archive.ReadByte();
                    if (nextByte == -1) nextByte = 0;
                    _code = (_code << 8) | (uint)nextByte;
                    _compressedSize++;
                }
            }

            return y;
        }

        public void CountByte()
        {
            if (_mode != ModeSet.Compress)
                throw new InvalidOperationException("CountByte only available in compress mode");
                
            _uncompressedSize++;
        }

        private void FlushBuffer()
        {
            if (_outputPosition > 0)
            {
                _archive.Write(_outputBuffer, 0, _outputPosition);
                _totalCompressed += _outputPosition;
                _outputPosition = 0;
            }
        }

        public void Flush()
        {
            if (_mode == ModeSet.Compress)
            {
                for (int i = 0; i < 4; i++)
                {
                    _outputBuffer[_outputPosition++] = (byte)(_high >> 24);
                    _high <<= 8;
                }
                
                FlushBuffer();
                
                _totalUncompressed += _uncompressedSize;
                Console.WriteLine($"{_totalUncompressed,15} -> {_totalCompressed + 10,15}" +
                    "\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b\b");
                
                _uncompressedSize = 0;
                _compressedSize = 0;
                _low = 0;
                _high = 0xFFFFFFFF;
            }
        }

        public void Dispose()
        {
            Flush();
        }
    }
}