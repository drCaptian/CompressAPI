using Compressor.consts;

namespace Compressor;

public class Predictor : IDisposable
{
    private const int NUM_CONTEXTS = 11;
    
    private int _currentByte;     
    private int _nibble;          
    private int _bitCount;       
    private readonly HashTable<byte> _hashTable;
    private readonly StateMap[] _stateMaps;
    private readonly byte[][] _contextPointers;
    private readonly byte[] _order1Table;
    private readonly Mix[] _mixers;
    private readonly APM _apm1, _apm2, _apm3;

    public Predictor(int memory)
    {
        _currentByte = 0;
        _nibble = 1;
        _bitCount = 0;
        
        _hashTable = new HashTable<byte>(16, memory / 2);
        _stateMaps = new StateMap[NUM_CONTEXTS];
        _contextPointers = new byte[NUM_CONTEXTS][];
        _order1Table = new byte[0x40000]; 
        _mixers = new Mix[NUM_CONTEXTS - 1];
        
        for (int i = 0; i < NUM_CONTEXTS; i++)
        {
            _stateMaps[i] = new StateMap();
            _contextPointers[i] = _order1Table;
        }
        
        for (int i = 0; i < NUM_CONTEXTS - 1; i++)
        {
            _mixers[i] = new Mix();
        }
        
        _apm1 = new APM(0x10000);
        _apm2 = new APM(0x10000);
        _apm3 = new APM(0x10000);
    }

    public int Predict(LZP lzp)
    {
        if (_currentByte == 0)
        {
            return lzp.GetProbability();
        }
        
        int predictedByte = lzp.PredictByte();
        bool consistent = predictedByte + 256 >> 8 - _bitCount == _currentByte;
        uint context4 = lzp.Context4;
        uint context8 = (lzp.Context8 << 4) - 1;
        
        if ((_bitCount & 3) == 0)
        {
            predictedByte &= -(consistent ? 1 : 0);
            uint context4Shifted = context4 << 8;
            
            if (_bitCount == 0)
            {
                _contextPointers[0] = _order1Table + ((context4 >> 16) & 0xFF00);
                _contextPointers[1] = _order1Table + ((context4 >> 8) & 0xFF00) + 0x10000;
                _contextPointers[2] = _order1Table + (context4 & 0xFF00) + 0x20000;
                _contextPointers[3] = _order1Table + ((context4 << 8) & 0xFF00) + 0x30000;
            }
            
            UpdateHashContexts(context4Shifted, context8, _currentByte, predictedByte, lzp);
        }
        
        return MixPredictions(consistent ? 0x100 : 0);
    }

    private void UpdateHashContexts(uint context4, uint context8, int currentByte, int predictedByte, LZP lzp)
    {
        _contextPointers[4] = _hashTable.Get((context4 & 0xFFFF00) - (uint)currentByte);
        _contextPointers[5] = _hashTable.Get((context4 & 0xFFFFFF00) * 3 + (uint)currentByte);
        _contextPointers[6] = _hashTable.Get(context4 * 7 + (uint)currentByte);
        
        _contextPointers[7] = _hashTable.Get((context8 * 5 & 0xFFFFFC) + (uint)currentByte);
        _contextPointers[8] = _hashTable.Get((context8 * 11 & 0xFFFFFF0) + (uint)currentByte + (uint)predictedByte * 13);
        
        _contextPointers[9] = _hashTable.Get(lzp.Word0 * 5 + (uint)currentByte + (uint)predictedByte * 17);
        _contextPointers[10] = _hashTable.Get(lzp.Word1 * 7 + lzp.Word0 * 11 + (uint)currentByte + (uint)predictedByte * 37);
    }

    private int MixPredictions(int consistentFlag)
    {
        int prediction = 0;
        
        byte state = _contextPointers[0][_currentByte];
        prediction = Stretch.Compute(_stateMaps[0].Predict(state));
        
        for (int i = 1; i < NUM_CONTEXTS; i++)
        {
            byte contextState = _contextPointers[i][i < 4 ? _currentByte : _nibble];
            int nextPrediction = Stretch.Compute(_stateMaps[i].Predict(contextState));
            prediction = _mixers[i - 1].Predict(prediction, nextPrediction, contextState + consistentFlag);
        }
        
        prediction = _apm1.Predict(512, prediction * 2, _currentByte + (_contextPointers[8][0] * 256) & 0xFFFF);
        prediction = (prediction * 3 + (prediction >> 2)) >> 2;
        
        prediction = _apm2.Predict(512, prediction * 2, (int)((LZP.Context4 << 8) & 0xFF00 | _currentByte));
        prediction = (prediction * 3 + (prediction >> 2)) >> 2;
        
        prediction = _apm3.Predict(512, prediction * 2, (int)(context4 * 3 + _currentByte) & 0xFFFF);
        prediction = (prediction * 3 + (prediction >> 2)) >> 2;
        
        return Squash.Compute(prediction);
    }

    public void Update(int bit)
    {
        if (bit != 0 && bit != 1)
            throw new ArgumentException("Bit must be 0 or 1");
            
        if (_currentByte == 0)
        {
            _currentByte = 1 - bit;
        }
        else
        {
            // Обновляем все модели
            for (int i = 0; i < NUM_CONTEXTS; i++)
            {
                byte state = _contextPointers[i][i < 4 ? _currentByte : _nibble];
                _stateMaps[i].Update(bit);
                _contextPointers[i][i < 4 ? _currentByte : _nibble] = StateTable.NextState(state, bit);
                
                if (i > 0)
                    _mixers[i - 1].Update(bit);
            }
            
            _currentByte = (_currentByte << 1) | bit;
            if (++_bitCount == 8) 
            {
                _bitCount = _currentByte = 0;
            }
            
            _nibble = (_nibble << 1) | bit;
            if (_nibble >= 16) _nibble = 1;
            
            _apm1.Update(bit);
            _apm2.Update(bit);
            _apm3.Update(bit);
        }
    }

    public void Dispose()
    {
        _hashTable.Dispose();
        foreach (var sm in _stateMaps) sm.Dispose();
        foreach (var m in _mixers) m.Dispose();
        _apm1.Dispose();
        _apm2.Dispose();
        _apm3.Dispose();
    }
}