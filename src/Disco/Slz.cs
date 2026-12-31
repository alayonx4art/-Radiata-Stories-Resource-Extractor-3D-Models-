namespace RadiataTools;

// Descompresor SLZ (formato de compresión de tri-Ace)
public static class Slz
{
    public static bool EsSlz(byte[] d, int p) =>
        p + 16 <= d.Length && d[p] == 'S' && d[p + 1] == 'L' && d[p + 2] == 'Z' && d[p + 3] <= 3;

    public static byte[] Descomprimir(byte[] d, int p, int max = int.MaxValue)
    {
        int modo = d[p + 3];
        int cs = BitConverter.ToInt32(d, p + 4);
        int us = BitConverter.ToInt32(d, p + 8);
        if (cs < 0 || us < 0 || us > 0x4000000)
            return null;
        us = Math.Min(us, max);
        var o = new byte[us];
        int s = p + 16;
        int e = Math.Min(d.Length, s + cs);
        int r = 0;
        if (modo == 0)
        {
            Array.Copy(d, s, o, 0, Math.Max(0, Math.Min(us, e - s)));
            return o;
        }
        uint flags = 0;
        while (r < us)
        {
            flags >>= 1;
            if (flags <= 0xFFFF)
            {
                if (s >= e)
                    break;
                flags = 0x00FF0000u | d[s++];
                if (modo == 3)
                {
                    if (s >= e)
                        break;
                    flags |= 0xFF000000u | ((uint)d[s++] << 8);
                }
            }
            if ((flags & 1) != 0)
            {
                if (s >= e)
                    break;
                o[r++] = d[s++];
                if (modo == 3 && r < us)
                {
                    if (s >= e)
                        break;
                    o[r++] = d[s++];
                }
            }
            else
            {
                if (s + 2 > e)
                    break;
                int pos = d[s++];
                int len = d[s++];
                if (modo == 2 && len >= 0xF0)
                {
                    if (len > 0xF0)
                        len = (len & 0xF) + 3;
                    else
                    {
                        len = pos + 0x13;
                        if (s >= e)
                            break;
                        pos = d[s++];
                    }
                    while (len-- > 0 && r < us)
                        o[r++] = (byte)pos;
                }
                else
                {
                    pos |= (len & 0xF) << 8;
                    len = (len >> 4) + 3;
                    if (modo == 3)
                    {
                        len = (len - 1) << 1;
                        pos <<= 1;
                    }
                    if (pos == 0)
                        break;
                    while (len-- > 0 && r < us)
                    {
                        if (r - pos < 0)
                            return o;
                        o[r] = o[r - pos];
                        r++;
                    }
                }
            }
        }
        return o;
    }
}
