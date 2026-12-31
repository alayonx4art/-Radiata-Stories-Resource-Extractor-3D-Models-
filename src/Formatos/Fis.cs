namespace RadiataTools;

public class Textura
{
    public string Nombre;
    public ulong Id;
    public int Pos;
    public int W;
    public int H;
    public int Psm; // formato de píxel del GS: 0x13 = 8 bits, 0x14 = 4 bits
    public int Paleta;
    public byte[] Rgba;
    public int Fis;
    public bool Vacia;
}

// Texturas incrustadas (bloques FIS): subidas GIF al GS en PSMCT32, reinterpretadas como 8 o 4 bits
public static class Fis
{
    static ulong U64(byte[] o, int i) => BitConverter.ToUInt64(o, i);

    record Subida(int I, int W, int H, int Psm, int Ini, int Len);

    static List<Subida> Subidas(byte[] o, int a, int b)
    {
        var r = new List<Subida>();
        b = Math.Min(b, o.Length - 112);
        int i = a;
        while (i < b - 16)
        {
            if (U64(o, i) == 0x1000000000008004UL && U64(o, i + 8) == 0xE)
            {
                var regs = new Dictionary<ulong, ulong>();
                for (int k = 0; k < 4; k++)
                    regs[U64(o, i + 16 + k * 16 + 8)] = U64(o, i + 16 + k * 16);
                int g = i + 96;
                ulong t2 = U64(o, g);
                int nq = (int)(t2 & 0x7fff);
                if (((t2 >> 58) & 3) == 2 && regs.ContainsKey(0x52) && regs.ContainsKey(0x50))
                {
                    int w = (int)(regs[0x52] & 0xfff);
                    int h = (int)((regs[0x52] >> 32) & 0xfff);
                    int psm = (int)((regs[0x50] >> 56) & 63);
                    int ini = g + 16;
                    int len = Math.Min(nq * 16, o.Length - ini);
                    r.Add(new Subida(i, w, h, psm, ini, len));
                    i = ini + nq * 16;
                    continue;
                }
            }
            i += 16;
        }
        return r;
    }

    static byte[] PaletaDesordenada(byte[] o, int ini)
    {
        var p = new byte[1024];
        Array.Copy(o, ini, p, 0, Math.Min(1024, o.Length - ini));
        var q = (byte[])p.Clone();
        for (int blk = 0; blk < 8; blk++)
        for (int k = 0; k < 8; k++)
        {
            Array.Copy(p, (blk * 32 + 8 + k) * 4, q, (blk * 32 + 16 + k) * 4, 4);
            Array.Copy(p, (blk * 32 + 16 + k) * 4, q, (blk * 32 + 8 + k) * 4, 4);
        }
        return q;
    }

    public static List<Textura> Leer(byte[] o, int a, int b)
    {
        var res = new List<Textura>();
        var U = Subidas(o, a, b);
        Subida clut = null;
        // una sola subida: textura a todo color, sin paleta (32, 24 o 16 bits)
        if (U.Count == 1 && U[0].Psm <= 2)
        {
            var s = U[0];
            int by =
                s.Psm == 0 ? 4
                : s.Psm == 1 ? 3
                : 2;
            if (s.W <= 0 || s.H <= 0 || s.W > 1024 || s.H > 1024)
                return res;
            var px = new byte[s.W * s.H * 4];
            bool vac = true;
            for (int k = 0; k < s.W * s.H; k++)
            {
                int q = s.Ini + k * by;
                if (q + by > o.Length || (k + 1) * by > s.Len)
                    break;
                int al = 128;
                if (by == 2)
                {
                    int v = o[q] | o[q + 1] << 8;
                    px[k * 4] = (byte)((v & 31) * 255 / 31);
                    px[k * 4 + 1] = (byte)(((v >> 5) & 31) * 255 / 31);
                    px[k * 4 + 2] = (byte)(((v >> 10) & 31) * 255 / 31);
                    al = (v & 0x8000) != 0 ? 128 : 0;
                }
                else
                {
                    px[k * 4] = o[q];
                    px[k * 4 + 1] = o[q + 1];
                    px[k * 4 + 2] = o[q + 2];
                    if (by == 4)
                        al = o[q + 3];
                }
                px[k * 4 + 3] = (byte)Math.Min(255, al * 255 / 128);
                if (px[k * 4 + 3] > 8)
                    vac = false;
            }
            res.Add(
                new Textura
                {
                    Pos = s.I,
                    W = s.W,
                    H = s.H,
                    Psm = s.Psm,
                    Rgba = px,
                    Vacia = vac,
                }
            );
            return res;
        }
        foreach (var s in U)
        {
            int hd = s.I - 0x90;
            bool imagen = hd > a && BitConverter.ToUInt16(o, hd) == s.W && BitConverter.ToUInt16(o, hd + 2) == s.H; // la imagen repite su tamaño en la cabecera; la paleta no
            if (!imagen && s.Psm == 0 && s.W <= 16 && s.H <= 16)
            {
                clut = s;
                continue;
            }
            if (clut == null)
                continue;
            int ps = 0x13;
            int tw;
            int th;
            int W = BitConverter.ToUInt16(o, hd);
            int H = BitConverter.ToUInt16(o, hd + 2);
            if (hd >= 0 && W == s.W && H == s.H)
            {
                ps = BitConverter.ToUInt16(o, hd + 12);
                tw = o[hd + 14];
                th = o[hd + 15];
            }
            else
            {
                tw = Log2(s.W * 2);
                th = Log2(s.H * 2);
            }
            if (tw > 10 || th > 10)
                continue;
            int TW = 1 << tw;
            int TH = 1 << th;
            int bw = Math.Max(1, s.W / 64);
            var mem = new byte[1 << 21];
            for (int y = 0; y < s.H; y++)
            for (int x = 0; x < s.W; x++)
            {
                int src = s.Ini + (y * s.W + x) * 4;
                if (src + 4 > s.Ini + s.Len)
                    break;
                int ad = Gs.Addr32(x, y, bw);
                if (ad + 4 > mem.Length)
                    continue;
                Array.Copy(o, src, mem, ad, 4);
            }
            var pals = new List<byte[]>();
            int[] idx = new int[TW * TH];
            bool lineal = s.Psm == ps; // subida directa en el mismo formato: datos lineales
            if (lineal && ps == 0x13)
            {
                for (int k = 0; k < idx.Length && k < s.Len; k++)
                    idx[k] = o[s.Ini + k];
                pals.Add(PaletaDesordenada(o, clut.Ini));
            }
            else if (lineal && ps == 0x14)
            {
                for (int k = 0; k < idx.Length && k / 2 < s.Len; k++)
                {
                    int bt = o[s.Ini + k / 2];
                    idx[k] = (k & 1) != 0 ? bt >> 4 : bt & 15;
                }
            }
            if (lineal && ps == 0x13) { }
            else if (ps == 0x13)
            {
                int bw8 = Math.Max(2, TW >= 128 ? bw * 2 : 2);
                for (int y = 0; y < TH; y++)
                for (int x = 0; x < TW; x++)
                {
                    int ad = Gs.Addr8(x, y, bw8);
                    idx[y * TW + x] = ad < mem.Length ? mem[ad] : 0;
                }
                pals.Add(PaletaDesordenada(o, clut.Ini));
            }
            else if (ps == 0x14)
            {
                if (!lineal)
                    for (int y = 0; y < TH; y++)
                    for (int x = 0; x < TW; x++)
                    {
                        int nb = Gs.Addr4(x, y, Math.Max(2, bw * 2));
                        int bt = (nb >> 1) < mem.Length ? mem[nb >> 1] : 0;
                        idx[y * TW + x] = (nb & 1) != 0 ? bt >> 4 : bt & 15;
                    }
                // hasta 16 paletas de 16 colores en una sola subida, en bloques de 8×2
                int cuantas = clut.W >= 16 ? Math.Max(1, clut.W * clut.H / 16) : 1;
                for (int n = 0; n < cuantas; n++)
                {
                    var p = new byte[64];
                    int cx = (n & 1) * 8;
                    int cy = (n >> 1) * 2;
                    if (clut.W < 16)
                    {
                        cx = 0;
                        cy = n * 2;
                    }
                    for (int k = 0; k < 16; k++)
                    {
                        int c = clut.Ini + ((cy + (k >> 3)) * clut.W + cx + (k & 7)) * 4;
                        if (clut.H < 2)
                            c = clut.Ini + k * 4;
                        if (c + 4 <= clut.Ini + clut.Len)
                            Array.Copy(o, c, p, k * 4, 4);
                    }
                    pals.Add(p);
                }
            }
            else
                continue;
            int np = 0;
            foreach (var pal in pals)
            {
                var px = new byte[TW * TH * 4];
                for (int k = 0; k < idx.Length; k++)
                {
                    int c = idx[k] * 4;
                    px[k * 4] = pal[c];
                    px[k * 4 + 1] = pal[c + 1];
                    px[k * 4 + 2] = pal[c + 2];
                    px[k * 4 + 3] = (byte)Math.Min(255, pal[c + 3] * 255 / 128);
                }
                bool vac = true;
                for (int k = 3; k < px.Length; k += 4)
                    if (px[k] > 8)
                    {
                        vac = false;
                        break;
                    }
                res.Add(
                    new Textura
                    {
                        Pos = s.I,
                        W = TW,
                        H = TH,
                        Psm = ps,
                        Rgba = px,
                        Paleta = np++,
                        Vacia = vac,
                    }
                );
            }
        }
        return res;
    }

    // Todas las texturas del bloque, con su identificador ('raXX' + número)
    public static List<Textura> Todas(byte[] o)
    {
        var r = new List<Textura>();
        foreach (int p in Modelo.Busca(o, "FIS\0"))
        {
            if (p + 0x90 > o.Length || BitConverter.ToUInt32(o, p + 8) != 0)
                continue; // el nombre puede ser raXX, 27…; no se exige ninguno
            int tam = BitConverter.ToInt32(o, p + 4);
            if (tam <= 0 || p + tam > o.Length + 16)
                continue;
            ulong id = U64(o, p + 0x14);
            foreach (var t in Leer(o, p, Math.Min(o.Length, p + tam + 16)))
            {
                t.Id = id;
                t.Fis = p;
                t.Nombre =
                    $"{string.Concat(Enumerable.Range(0x14, 4).Select(k => char.IsAsciiLetterOrDigit((char)o[p + k]) ? ((char)o[p + k]).ToString() : ""))}_{BitConverter.ToUInt32(o, p + 0x18):X4}{(t.Paleta == 0 ? "" : t.Paleta == 1 ? "b" : "_p" + (t.Paleta + 1))}";
                r.Add(t);
            }
        }
        return r;
    }

    static int Log2(int v)
    {
        int r = 0;
        while ((1 << (r + 1)) <= v)
            r++;
        return r;
    }
}
