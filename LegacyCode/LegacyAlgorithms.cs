using System.Diagnostics;

namespace LegacyCode;

internal static unsafe class LegacyAlgorithms
{
    internal static void ApplyLevelUnsafe(
        byte[] target,
        byte[] source,
        int length)
    {
        Debug.Assert(target != null);
        Debug.Assert(source != null);
        Debug.Assert(target.Length >= length);
        Debug.Assert(source.Length >= length);

        fixed (byte* pIBuff = source, pOBuff = target)
        {
            byte* pSrc = pIBuff;
            byte* pObj = pOBuff;

            var got = false;
            var isnew = false;

            for (var l = 0; l < length; l++)
            {
                var c = *pObj;
                var m = *pSrc;

                for (var j = 0; j <= 7; j++)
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
                        else if (isnew)
                        {
                            got = true;
                            isnew = false;
                        }
                    }
                }

                *pObj = c;

                pObj++;
                pSrc++;
            }
        }
    }
}