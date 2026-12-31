using System.Runtime.InteropServices;

namespace RadiataTools;

// Decodifica una imagen completa (tipo I) de MPEG-2
static class CuadroI
{
    static readonly int[] T14 = Tab(Tablas.B14);
    static readonly int[] T15 = Tab(Tablas.B15);
    static readonly int[] TL = TabDc(Tablas.LumC, Tablas.LumB);
    static readonly int[] TC = TabDc(Tablas.CroC, Tablas.CroB);
    static readonly int[] TI = TabInc();

    static int[] Tab(int[] v)
    {
        var t = new int[65536];
        Array.Fill(t, -1);
        for (int k = 0; k < v.Length / 2; k++)
        {
            int c = v[2 * k];
            int b = v[2 * k + 1];
            for (int q = 0; q < 1 << (16 - b); q++)
                t[(c << (16 - b)) | q] = k << 8 | b;
        }
        return t;
    }

    static int[] TabDc(int[] c, int[] b)
    {
        var t = new int[1024];
        Array.Fill(t, -1);
        for (int k = 0; k < 12; k++)
        for (int q = 0; q < 1 << (10 - b[k]); q++)
            t[(c[k] << (10 - b[k])) | q] = k << 8 | b[k];
        return t;
    }

    static int[] TabInc()
    {
        var v = Tablas.Inc;
        var t = new int[2048];
        Array.Fill(t, -1);
        for (int k = 0; k < v.Length / 2; k++)
        for (int q = 0; q < 1 << (11 - v[2 * k + 1]); q++)
            t[(v[2 * k] << (11 - v[2 * k + 1])) | q] = k << 8 | v[2 * k + 1];
        return t;
    }

    ref struct Bits
    {
        ReadOnlySpan<byte> b;
        public int P;

        public Bits(ReadOnlySpan<byte> x)
        {
            b = x;
            P = 0;
        }

        public int Ver(int n)
        {
            int i = P >> 3;
            ulong v = 0;
            for (int k = 0; k < 5; k++)
                v = v << 8 | (uint)(i + k < b.Length ? b[i + k] : 0);
            return (int)(v >> (40 - (P & 7) - n) & ((1u << n) - 1));
        }

        public int Lee(int n)
        {
            int v = Ver(n);
            P += n;
            return v;
        }

        public bool Fin => P >> 3 >= b.Length;
    }

    static readonly float[] Cs = Enumerable
        .Range(0, 64)
        .Select(i =>
        {
            int x = i >> 3;
            int u = i & 7;
            return (float)((u == 0 ? Math.Sqrt(0.125) : 0.5) * Math.Cos((2 * x + 1) * u * Math.PI / 16));
        })
        .ToArray();

    static void Idct(Span<int> c, byte[] o, int p, int st)
    {
        Span<float> t = stackalloc float[64];
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
        {
            float s = 0;
            for (int u = 0; u < 8; u++)
            {
                int v = c[y * 8 + u];
                if (v != 0)
                    s += v * Cs[x * 8 + u];
            }
            t[y * 8 + x] = s;
        }
        for (int x = 0; x < 8; x++)
        for (int y = 0; y < 8; y++)
        {
            float s = 0;
            for (int v = 0; v < 8; v++)
                s += t[v * 8 + x] * Cs[y * 8 + v];
            o[p + y * st + x] = (byte)Math.Clamp((int)MathF.Round(s), 0, 255);
        }
    }

    static bool Trozo(byte[] b, int i, int c) =>
        b[i] == 0 && b[i + 1] == 0 && b[i + 2] == 1 && (c < 0 || b[i + 3] == c);

    public static byte[] Decodificar(byte[] b, out int W, out int H)
    {
        W = H = 0;
        int i = 0;
        int n = b.Length;
        while (i + 4 < n && !Trozo(b, i, 0xb3))
            i++;
        if (i + 150 > n)
            return null;
        var s = new Bits(b.AsSpan(i + 4));
        W = s.Lee(12);
        H = s.Lee(12);
        s.Lee(4 + 4);
        s.Lee(18);
        s.Lee(1 + 10 + 1);
        var Q = new int[64];
        if (s.Lee(1) == 1)
            for (int k = 0; k < 64; k++)
                Q[Tablas.Zig[k]] = s.Lee(8);
        else
        {
            int[] df =
            {
                8,
                16,
                19,
                22,
                26,
                27,
                29,
                34,
                16,
                16,
                22,
                24,
                27,
                29,
                34,
                37,
                19,
                22,
                26,
                27,
                29,
                34,
                34,
                38,
                22,
                22,
                26,
                27,
                29,
                34,
                37,
                40,
                22,
                26,
                27,
                29,
                32,
                35,
                40,
                48,
                26,
                27,
                29,
                32,
                35,
                40,
                48,
                58,
                26,
                27,
                29,
                34,
                38,
                46,
                56,
                69,
                27,
                29,
                35,
                38,
                46,
                56,
                69,
                83,
            };
            df.CopyTo(Q, 0);
        }
        if (W < 16 || H < 16 || W > 1920 || H > 1200)
            return null;
        int p = i + 4;
        while (p + 8 < n && !Trozo(b, p, 0))
            p++;
        if (p + 8 >= n || (b[p + 5] >> 3 & 7) != 1)
            return null;
        int prec = 0;
        int est = 3;
        bool fpfd = true;
        bool noLin = false;
        bool v15 = false;
        bool alt = false;
        int fin = p + 4;
        int j = p + 4;
        bool comp = false;
        while (fin + 4 < n)
        {
            if (Trozo(b, fin, -1))
            {
                int c = b[fin + 3];
                if (c == 0 || c == 0xb3 || c == 0xb8 || c == 0xb7 || c == 0xb9)
                {
                    comp = true;
                    break;
                }
                if (c == 0xb5 && b[fin + 4] >> 4 == 8)
                {
                    var x = new Bits(b.AsSpan(fin + 4));
                    x.Lee(20);
                    prec = x.Lee(2);
                    est = x.Lee(2);
                    x.Lee(1);
                    fpfd = x.Lee(1) == 1;
                    x.Lee(1);
                    noLin = x.Lee(1) == 1;
                    v15 = x.Lee(1) == 1;
                    alt = x.Lee(1) == 1;
                }
                fin += 3;
            }
            fin++;
        }
        if (!comp || est != 3)
            return null;
        int mw = (W + 15) / 16;
        int mh = (H + 15) / 16;
        int cw = mw * 8;
        var Y = new byte[mw * 16 * mh * 16];
        var U = new byte[cw * mh * 8];
        var V = new byte[cw * mh * 8];
        Array.Fill(U, (byte)128);
        Array.Fill(V, (byte)128);
        var sc = alt ? Tablas.Alt : Tablas.Zig;
        Span<int> co = stackalloc int[64];
        Span<int> dc = stackalloc int[3];
        int ok = 0;
        for (int q = j; q + 4 < fin; q++)
        {
            if (!Trozo(b, q, -1) || b[q + 3] < 1 || b[q + 3] > 0xaf)
                continue;
            int fila = b[q + 3] - 1;
            int f2 = q + 4;
            while (f2 + 3 < fin && !Trozo(b, f2, -1))
                f2++;
            if (f2 + 3 >= fin)
                f2 = fin;
            var x = new Bits(b.AsSpan(q + 4, f2 - q - 4));
            int qs = x.Lee(5);
            while (x.Lee(1) == 1)
                x.Lee(8);
            int mb = fila * mw - 1;
            dc.Fill(1 << (7 + prec));
            if (fila >= mh)
                continue;
            while (!x.Fin && x.Ver(23) != 0)
            {
                int inc = 0;
                while (true)
                {
                    int t = TI[x.Ver(11)];
                    if (t < 0)
                    {
                        inc = -1;
                        break;
                    }
                    x.P += t & 255;
                    int v = t >> 8;
                    if (v == 33)
                    {
                        inc += 33;
                        continue;
                    }
                    if (v > 33)
                        continue;
                    inc += v + 1;
                    break;
                }
                if (inc < 0)
                    break;
                if (inc > 1)
                    dc.Fill(1 << (7 + prec));
                mb += inc;
                if (mb >= mw * mh)
                    break;
                bool nq = false;
                if (x.Lee(1) == 0)
                {
                    if (x.Lee(1) == 0)
                        break;
                    nq = true;
                }
                bool campo = !fpfd && x.Lee(1) == 1;
                if (nq)
                    qs = x.Lee(5);
                int esc = noLin ? Tablas.QNo[qs] : qs * 2;
                int mx = mb % mw;
                int my = mb / mw;
                bool mal = false;
                for (int bl = 0; bl < 6; bl++)
                {
                    co.Clear();
                    int cc = bl < 4 ? 0 : bl - 3;
                    int t = (cc == 0 ? TL : TC)[x.Ver(10)];
                    if (t < 0)
                    {
                        mal = true;
                        break;
                    }
                    x.P += t & 255;
                    int sz = t >> 8;
                    int df = 0;
                    if (sz > 0)
                    {
                        df = x.Lee(sz);
                        if (df < 1 << (sz - 1))
                            df -= (1 << sz) - 1;
                    }
                    dc[cc] += df;
                    co[0] = dc[cc] << (3 - prec);
                    int sum = co[0];
                    int k = 0;
                    var T = v15 ? T15 : T14;
                    while (true)
                    {
                        t = T[x.Ver(16)];
                        if (t < 0)
                        {
                            mal = true;
                            break;
                        }
                        x.P += t & 255;
                        int z = t >> 8;
                        int ru;
                        int le;
                        if (z == 112)
                            break;
                        if (z == 111)
                        {
                            ru = x.Lee(6);
                            le = x.Lee(12);
                            if (le >= 2048)
                                le -= 4096;
                        }
                        else
                        {
                            ru = Tablas.Salto[z];
                            le = Tablas.Nivel[z];
                            if (x.Lee(1) == 1)
                                le = -le;
                        }
                        k += ru + 1;
                        if (k > 63)
                        {
                            mal = true;
                            break;
                        }
                        int po = sc[k];
                        int va = Math.Clamp(le * Q[po] * esc / 16, -2048, 2047);
                        co[po] = va;
                        sum += va;
                    }
                    if (mal)
                        break;
                    if ((sum & 1) == 0)
                        co[63] ^= 1;
                    if (bl < 4)
                    {
                        int o = campo
                            ? (my * 16 + (bl >> 1)) * mw * 16 + mx * 16 + (bl & 1) * 8
                            : (my * 16 + (bl >> 1) * 8) * mw * 16 + mx * 16 + (bl & 1) * 8;
                        Idct(co, Y, o, campo ? mw * 32 : mw * 16);
                    }
                    else
                        Idct(co, bl == 4 ? U : V, my * 8 * cw + mx * 8, cw);
                }
                if (mal)
                    break;
                ok++;
            }
            q = f2 - 1;
        }
        if (ok < mw * mh / 2)
            return null;
        var R = new byte[W * H * 4];
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            float l = 1.164f * (Y[y * mw * 16 + x] - 16);
            float u = U[(y >> 1) * cw + (x >> 1)] - 128;
            float v = V[(y >> 1) * cw + (x >> 1)] - 128;
            int o = (y * W + x) * 4;
            R[o] = (byte)Math.Clamp(l + 1.596f * v, 0, 255);
            R[o + 1] = (byte)Math.Clamp(l - 0.813f * v - 0.391f * u, 0, 255);
            R[o + 2] = (byte)Math.Clamp(l + 2.018f * u, 0, 255);
            R[o + 3] = 255;
        }
        return R;
    }
}
