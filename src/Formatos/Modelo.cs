using System.Numerics;

namespace RadiataTools;

// Un lote VIF: normal, UV, color, posición y (si tiene piel) pesos, siempre en ese orden
public class Lote
{
    public byte[] Gif;
    public List<int> Tiras = new();
    public int N;
    public Vector3[] Pos;
    public Vector3[] Nrm;
    public Vector2[] Uv;
    public uint[] Col;
    public List<(int slot, float w)>[] Pesos;
}

public static class Modelo
{
    static uint U32(byte[] o, int i) => BitConverter.ToUInt32(o, i);

    static float F(byte[] o, int i) => BitConverter.ToSingle(o, i);

    static short S(byte[] o, int i) => BitConverter.ToInt16(o, i);

    public static List<int> Busca(byte[] o, string tag, int a = 0, int b = -1)
    {
        var r = new List<int>();
        if (b < 0)
            b = o.Length;
        byte t0 = (byte)tag[0];
        byte t1 = (byte)tag[1];
        byte t2 = (byte)tag[2];
        byte t3 = (byte)tag[3];
        for (int i = a; i <= b - 4; i++)
            if (o[i] == t0 && o[i + 1] == t1 && o[i + 2] == t2 && o[i + 3] == t3)
                r.Add(i);
        return r;
    }

    static Vector3[] V3(byte[] o, int r, int n, int bas, float escalaCorta)
    {
        var v = new Vector3[n];
        for (int k = 0; k < n; k++)
            v[k] = bas switch
            {
                0x6c => new(F(o, r + 16 * k), F(o, r + 16 * k + 4), F(o, r + 16 * k + 8)),
                0x68 => new(F(o, r + 12 * k), F(o, r + 12 * k + 4), F(o, r + 12 * k + 8)),
                0x6d => new Vector3(S(o, r + 8 * k), S(o, r + 8 * k + 2), S(o, r + 8 * k + 4)) * escalaCorta,
                0x69 => new Vector3(S(o, r + 6 * k), S(o, r + 6 * k + 2), S(o, r + 6 * k + 4)) * escalaCorta,
                _ => Vector3.Zero,
            };
        return v;
    }

    public static List<Lote> Lotes(byte[] o, int p)
    {
        int h18 = (int)U32(o, p + 0x48);
        int tam = (int)U32(o, p + 0xc);
        int i = p + 0x6c;
        int b = Math.Min(o.Length, p + (h18 > 0 ? h18 : tam));
        Lote cur = null;
        var res = new List<Lote>();
        int etapa = 0;
        int esperados = (int)U32(o, p + 0x44);
        while (i < b - 4)
        {
            uint c = U32(o, i);
            int cmd = (int)((c >> 24) & 0x7f);
            int num = (int)((c >> 16) & 0xff);
            if (num == 0)
                num = 256;
            int imm = (int)(c & 0xffff);
            if (cmd >= 0x60)
            {
                int vn = (cmd >> 2) & 3;
                int vl = cmd & 3;
                int sz = vl == 0 ? 4
                    : vl == 1 ? 2
                    : vl == 2 ? 1
                    : 0,
                    comps = vn + 1;
                int tot = (vn == 3 && vl == 3) ? num * 2 : num * comps * sz;
                tot = (tot + 3) & ~3;
                int addr = imm & 0x3ff;
                int bas = cmd & 0x6f;
                int r = i + 4;
                if (r + tot > o.Length)
                    break;
                if (bas == 0x6d && addr == 0 && num == 7)
                {
                    if (res.Count >= esperados)
                        break;
                    cur = new Lote();
                    res.Add(cur);
                    etapa = 0;
                }
                else if (cur != null)
                {
                    if (bas == 0x6c && addr == 7 && num == 14)
                        cur.Gif = o[r..(r + tot)];
                    else if (bas == 0x62 && addr == 21)
                        for (int k = 0; k < num; k++)
                            cur.Tiras.Add(o[r + k]);
                    else if (etapa == 0)
                    {
                        cur.N = num;
                        cur.Nrm = V3(o, r, num, bas, 1 / 4096f);
                        etapa = 1;
                    }
                    else if (bas == 0x65 && cur.Uv == null)
                    {
                        cur.Uv = new Vector2[num];
                        for (int k = 0; k < num; k++)
                            cur.Uv[k] = new(S(o, r + 4 * k) / 4096f, S(o, r + 4 * k + 2) / 4096f);
                    }
                    else if (cur.Col == null && (bas == 0x6e || bas == 0x62))
                    {
                        cur.Col = new uint[num];
                        for (int k = 0; k < num; k++)
                            cur.Col[k] =
                                bas == 0x6e
                                    ? U32(o, r + 4 * k)
                                    : (uint)(o[r + k] | o[r + k] << 8 | o[r + k] << 16 | 0x80 << 24);
                    }
                    else if (cur.Pos == null)
                        cur.Pos = V3(o, r, num, bas, 1 / 16f);
                    else if (bas == 0x6c && num == cur.N)
                    {
                        cur.Pesos ??= Enumerable.Range(0, num).Select(_ => new List<(int, float)>()).ToArray();
                        for (int k = 0; k < num; k++)
                        for (int q = 0; q < 2; q++)
                        {
                            float w = F(o, r + 16 * k + 8 * q + 4);
                            if (w > 0.0005f && w <= 1.01f)
                                cur.Pesos[k].Add((((int)U32(o, r + 16 * k + 8 * q) - 0x290) / 4, w));
                        }
                    }
                }
                i += 4 + tot;
            }
            else if (cmd == 0x50 || cmd == 0x51)
                i += 4 + imm * 16;
            else if (cmd == 0x20)
                i += 8;
            else if (cmd == 0x30 || cmd == 0x31)
                i += 20;
            else if (cmd == 0x4a)
                i += 4 + num * 8;
            else
                i += 4;
        }
        return res;
    }

    // Capa de reflejo que el juego calcula mientras corre: no hay textura guardada en el disco
    public static bool Reflejo(byte[] o, int p)
    {
        int h = (int)U32(o, p + 0x48);
        if (h <= 0)
            return false;
        int a = p + h + 16;
        int e = Math.Min(o.Length - 8, a + 0x60);
        for (int i = a; i < e; i += 4)
            if (U32(o, i) == 1000 || U32(o, i) == 0x4d6c5073u)
                return true;
        return false;
    }

    // Texturas de la malla: índice de material -> identificador. Si no trae identificadores, posiciones FIS propias o compartidas.
    public static (Dictionary<int, ulong> porIndice, List<ulong> orden, List<int> fis) Materiales(byte[] o, int p)
    {
        var d = new Dictionary<int, ulong>();
        var orden = new List<ulong>();
        var fis = new List<int>();
        int h18 = (int)U32(o, p + 0x48);
        int tam = (int)U32(o, p + 0xc);
        int a = p + (h18 > 0 ? h18 : 0x60);
        int e = Math.Min(o.Length - 24, p + tam);
        for (int i = a; i < e; i += 4)
        {
            if (o[i] == 'F' && o[i + 1] == 'I' && o[i + 2] == 'S' && o[i + 3] == 0)
            {
                fis.Add(i);
                int t = (int)U32(o, i + 4);
                if (t > 0x40 && i + t <= e + 32)
                    i += (t & ~3) - 4;
                continue;
            }
            if (
                fis.Count == 0
                && o[i] == 'r'
                && o[i + 1] == 'a'
                && o[i + 2] >= '0'
                && o[i + 2] <= '9'
                && o[i + 3] >= '0'
                && o[i + 3] <= '9'
            )
            {
                ulong id = BitConverter.ToUInt64(o, i);
                uint f = U32(o, i + 16);
                if ((f >> 16) == 0 || (f >> 16) > 0xff00 || (f & 0xffff) > 64)
                    continue;
                d.TryAdd((int)(f & 0xffff), id);
                if (!orden.Contains(id))
                    orden.Add(id);
            }
        }
        // referencia compartida: registro (4 | material<<16) y, 36 bytes después, un salto hacia atrás a la textura de otra malla.
        // Los materiales sin referencia usan, en orden, las texturas que trae la propia malla.
        var otra = new SortedDictionary<int, int>();
        int nm = (int)U32(o, p + 0x50);
        if (nm < 1 || nm > 256)
            nm = 1;
        if (h18 > 0)
            for (int i = a + 16; i + 40 <= Math.Min(o.Length, p + tam + 0x40); i += 4)
            {
                uint u = U32(o, i);
                if (u == 0x00534946u)
                {
                    int t = (int)U32(o, i + 4);
                    if (t > 0x40 && i + t <= e + 32)
                    {
                        i += (t & ~3) - 4;
                        continue;
                    }
                }
                if ((u & 0xffff) != 4 || (u >> 16) >= 256)
                    continue;
                int v = (int)U32(o, i + 36);
                if (v >= 0)
                    continue;
                long d2 = (long)i + 36 - 56 + v;
                if (d2 >= 0 && d2 + 8 < o.Length && U32(o, (int)d2) == 0x00534946u)
                {
                    otra.TryAdd((int)(u >> 16), (int)d2);
                    i += 36;
                }
            }
        if (otra.Count > 0)
        {
            var propias = new Queue<int>(fis);
            var r = new List<int>();
            int tot = Math.Max(nm, otra.Keys.Max() + 1);
            for (int k = 0; k < tot; k++)
                r.Add(
                    otra.TryGetValue(k, out int z) ? z
                    : propias.Count > 0 ? propias.Dequeue()
                    : -1
                );
            fis = r;
        }
        return (d, orden, fis);
    }
}
