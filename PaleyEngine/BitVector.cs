using PaleyEngine.Database;
using System.Diagnostics;

namespace PaleyEngine;

internal class BitVector
{
    private readonly string _dataPath;
    private readonly int _fileLength;
    private readonly int _fileSplit;
    private readonly int _bitmapLength;

    private readonly byte[] _vector;

    internal BitVector(string dataPathname, int fileLength, int fileSplit, int bitmapLength)
    {
        _dataPath = dataPathname;
        _fileLength = fileLength;
        _fileSplit = fileSplit;
        _bitmapLength = bitmapLength;

        _vector = new byte[_fileLength];
    }

    internal long Tally()
    {
        return BitVectorOperations.Tally(_vector);
    }

    internal void GetData(ValueEntry value)
    {
        GetData(value.Offset, value.Number);
    }

    internal void GetData(long offset, long number)
    {
        if(number <= 0)
        {
            return;
        }

        using var stream = new FileStream(_dataPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new BinaryReader(stream);

        //TODO: the -1 works for the trading floor data but not the test data - 21.11.26
        reader.BaseStream.Seek(offset - 1, SeekOrigin.Begin);

        for (int i = 0; i < number; ++i)
        {
            // read header
            // valueId is always 1 so isn't really a valueid
            Int32 valueId = reader.ReadInt32();
            Debug.Assert(valueId == 1);
            Int32 length = reader.ReadInt32();
            Int32 urnStart = reader.ReadInt32();
            Int32 urnEnd = reader.ReadInt32();
            Int32 uncompressedLength = reader.ReadInt32();
            // end read header

            if (length > _bitmapLength)
            {
                throw new PaleyEngineException("Data length is greater than bitmap length");
            }

            // get the data
            byte[] bitmap = reader.ReadBytes(length);

            AddData(bitmap, urnStart, length, uncompressedLength);
        }
    }

    //TODO: modernise this
    private void AddData(byte[] data, int urnStart, int length, int uncompressedLength)
    {
        Debug.Assert(data != null);

        var pIn = 0;

        int offset = urnStart / 8;
        int pOut = offset;

        if (uncompressedLength <= length)
        {
            // Hack - without this in extremely rare cases there is an array out of bounds
            //        Happened with the first cut of Define 2.0 - I have never been able to 
            //        recreate a LK database which causes it
            if (pOut + length >= _vector.Length)
            {
                while (pOut + length >= _vector.Length)
                {
                    --length;
                }
            }
            Debug.Assert(length >= 0);
            Debug.Assert(pOut + length <= _vector.Length);

            for (int l = 0; l < length; l++)
            {
                Debug.Assert(pOut <= _vector.Length);
                Debug.Assert(pIn <= data.Length);

                _vector[pOut++] |= data[pIn++];
            }

            return;
        }

        int iSeq = 0;

        for (int l = 0; l < length;)
        {
            if (data[pIn] == 0xFF)
            {
                iSeq = data[++pIn];
                while (iSeq-- > 0) _vector[pOut++] = 0xFF;
                pIn++;
                l += 2;
            }
            else
                if (data[pIn] == 0)
                {
                    iSeq = data[++pIn];
                    pOut += iSeq;
                    pIn++;
                    l += 2;
                }
                else
                {
                    _vector[pOut++] |= data[pIn++];
                    l++;
                }
        }
    }

    internal void AndVector(BitVector vector)
    {
        Debug.Assert(vector != null);
        Debug.Assert(vector != this);
        Debug.Assert(_fileLength == vector.Length);

        BitVectorOperations.And(_vector, vector._vector);
    }

    internal void OrVector(BitVector vector)
    {
        Debug.Assert(vector != null);
        Debug.Assert(vector != this);
        Debug.Assert(_fileLength == vector.Length);

        BitVectorOperations.Or(_vector, vector._vector);
    }

    internal void NotVector(BitVector vector)
    {
        Debug.Assert(vector != null);
        Debug.Assert(vector != this);
        Debug.Assert(_fileLength == vector.Length);

        BitVectorOperations.Not(_vector, vector._vector);
    }

    //TODO: remove when the safe version is fully tested
    internal unsafe void ApplyLevelUnsafe(BitVector vector)
    {
        Debug.Assert(vector != null);
        Debug.Assert(vector != this);
        Debug.Assert(_fileLength == vector.Length);

        fixed (byte* pIBuff = vector._vector, pOBuff = _vector)
        {
            byte* pSrc = pIBuff;
            byte* pObj = pOBuff;

            bool got = false;
            bool isnew = false;

            for (long l = 0; l < _fileLength; l++)
            {
                byte c = *pObj;
                byte m = *pSrc;

                for (int j = 0; j <= 7; j++)
                {
                    if ((m & (1 << j)) > 0)
                    {
                        isnew = true;
                        got = false;
                    }

                    if ((c & (1 << j)) > 0)
                    {
                        if (got)
                        {
                            c &= (byte)~(1 << j);
                        }
                        else
                        {
                            if (isnew)
                            {
                                got = true;
                                isnew = false;
                            }
                        }
                    }
                }

                *pObj = c;

                pObj++;
                pSrc++;
            }
        }
    }

    //
    // Performance Notes
    // -----------------
    //
    // Several alternative implementations of ApplyLevel were benchmarked
    // using BenchmarkDotNet during the PaleyEngine safe-code rewrite.
    //
    // Implementations tested:
    //
    // 1. ApplyLevelUnsafe
    //    Original unsafe implementation operating directly on byte buffers.
    //
    // 2. ApplyLevel (current implementation)
    //    Safe implementation operating on byte arrays.
    //
    // 3. ApplyLevelNew
    //    Experimental implementation using MemoryMarshal.Cast<byte, ulong>()
    //    to process the vector as 64-bit words, with a generic helper used
    //    for both ulong and byte tail processing.
    //
    // 4. ApplyLevelSpecialised
    //    Similar to ApplyLevelNew but using dedicated ulong and byte helpers
    //    rather than generic math.
    //
    // Results:
    //
    // - The current safe implementation was consistently competitive with the
    //   unsafe implementation.
    // - The generic ulong implementation produced mixed results and showed
    //   significant benchmark variability on larger datasets.
    // - The specialised ulong implementation was faster in some large-vector
    //   benchmarks, but the gains were relatively modest compared to the
    //   additional complexity and maintenance cost.
    // - No alternative implementation demonstrated a sufficiently large or
    //   consistent performance improvement to justify replacing the simple
    //   safe implementation.
    //
    // Decision:
    //
    // The current safe implementation was retained because it provides the
    // best balance of readability, maintainability, correctness and
    // performance. 
    //
    internal void ApplyLevel(BitVector vector)
    {
        Debug.Assert(vector != null);
        Debug.Assert(vector != this);
        Debug.Assert(_fileLength == vector.Length);

        var source = vector._vector;
        var target = _vector;

        var levelStarted = false;
        var levelMatched = false;

        for (var i = 0; i < _fileLength; i++)
        {
            var c = target[i];
            var m = source[i];

            for (var bit = 0; bit < 8; bit++)
            {
                var mask = (byte)(1 << bit);

                if ((m & mask) != 0)
                {
                    levelStarted = true;
                    levelMatched = false;
                }

                if ((c & mask) == 0)
                {
                    continue;
                }

                if (levelMatched)
                {
                    c &= (byte)~mask;
                }
                else if (levelStarted)
                {
                    levelMatched = true;
                    levelStarted = false;
                }
            }

            target[i] = c;
        }
    }

    internal int Length
    {
        get
        {
            Debug.Assert(_vector.Length == _fileLength);
            return _fileLength;
        }
    }

    internal void DumpVector(string pathname)
    {
        Debug.Assert(_vector != null);

        using var stream = new FileStream(pathname, FileMode.Create, FileAccess.Write, FileShare.None);
        using var writer = new BinaryWriter(stream);

        Debug.Assert(_vector.Length == _fileLength);
        writer.Write(_vector);
        writer.Flush();
    }

    // --- BEGIN: helpers for tests - remove when the safe version is fully tested
    internal byte[] GetBuffer()
    {
        return _vector;
    }

    internal BitVector Clone()
    {
        var clone = new BitVector(
            _dataPath,
            _fileLength,
            _fileSplit,
            _bitmapLength);

        Array.Copy(_vector, clone._vector, _vector.Length);

        return clone;
    }
    //--- END
}
