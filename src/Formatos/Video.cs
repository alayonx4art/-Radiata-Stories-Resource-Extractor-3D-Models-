using System.Runtime.InteropServices;

namespace RadiataTools;

// Videos del juego: MPEG-2 de PS2 (paquetes PES) con una capa encima. Cada sector lleva la misma clave de 2048 bytes
// y, por cada palabra de 8 bytes, una suma que crece cada 64 bytes: dato = ((disco ^ clave) ^ n) - n
public static class Video
{
    static readonly ulong[] K = MemoryMarshal.Cast<byte, ulong>(Tablas.Clave).ToArray();

    static ulong Suma(int k) => (ulong)(0x39 + (k >> 3));

    public static void Quitar(byte[] b, int desde = 0, int largo = -1)
    {
        if (largo < 0)
            largo = b.Length - desde;
        var w = MemoryMarshal.Cast<byte, ulong>(b.AsSpan(desde, largo / 2048 * 2048));
        for (int i = 0; i < w.Length; i++)
        {
            int k = i & 255;
            ulong n = Suma(k);
            w[i] = ((w[i] ^ K[k]) ^ n) - n;
        }
    }

    static bool Cod(byte[] b, int p, int c) =>
        p + 4 <= b.Length && b[p] == 0 && b[p + 1] == 0 && b[p + 2] == 1 && b[p + 3] == c;

    public static bool EsPaquete(byte[] b, int p) => Cod(b, p, 0xba) && (b[p + 4] & 0xc4) == 0x44;

    // comienzo de un paquete en un sector todavía tapado (se destapan solo las dos primeras palabras)
    public static bool Tapado(byte[] b, int p, out bool inicio)
    {
        var w = MemoryMarshal.Cast<byte, ulong>(b.AsSpan(p, 24));
        Span<ulong> q = stackalloc ulong[3];
        for (int k = 0; k < 3; k++)
        {
            ulong n = Suma(k);
            q[k] = ((w[k] ^ K[k]) ^ n) - n;
        }
        var c = MemoryMarshal.Cast<ulong, byte>(q);
        bool ok =
            c[0] == 0
            && c[1] == 0
            && c[2] == 1
            && c[3] == 0xba
            && (c[4] & 0xc4) == 0x44
            && c[14] == 0
            && c[15] == 0
            && c[16] == 1;
        inicio = ok && c[17] == 0xbb;
        return ok;
    }

    static long Pts(byte[] b, int p) =>
        ((long)(b[p] >> 1 & 7) << 30)
        | ((long)b[p + 1] << 22)
        | ((long)(b[p + 2] >> 1) << 15)
        | ((long)b[p + 3] << 7)
        | ((long)b[p + 4] >> 1);

    public record struct Trozo(int Tipo, byte[] Datos, long Pts, long Sector); // Tipo: 0 video, 1 audio PCM, 2 audio propio del juego

    // recorre los paquetes en orden; se detiene al final del video
    public static IEnumerable<Trozo> Paquetes(Disco d, long s0, long nsec)
    {
        const int B = 1024;
        long s = s0;
        long fin = s0 + nsec;
        byte[] b = Array.Empty<byte>();
        long baseByte = 0;
        int p = 0;
        while (true)
        {
            if (p + 5000 > b.Length && s < fin) // rellenar
            {
                int resto = Math.Max(0, b.Length - p);
                int cu = (int)Math.Min(B, fin - s);
                var x = d.Leer(s, cu * 2048);
                if (x.Length < 2048)
                    s = fin;
                else
                {
                    Quitar(x);
                    var y = new byte[resto + x.Length];
                    Buffer.BlockCopy(b, p, y, 0, resto);
                    Buffer.BlockCopy(x, 0, y, resto, x.Length);
                    b = y;
                    baseByte = (s - s0) * 2048 - resto;
                    s += x.Length / 2048;
                    p = 0;
                }
            }
            if (p + 16 > b.Length)
                yield break;
            long sec = s0 + (baseByte + p) / 2048;
            if (EsPaquete(b, p))
            {
                if (Cod(b, p + 14, 0xbb) && baseByte + p > 0)
                    yield break;
                p += 14 + (b[p + 13] & 7);
                continue;
            }
            if (b[p] == 0 && b[p + 1] == 0 && b[p + 2] == 1 && b[p + 3] >= 0xbb)
            {
                int L = b[p + 4] << 8 | b[p + 5];
                int id = b[p + 3];
                int f = p + 6 + L;
                if (f > b.Length)
                {
                    if (s < fin)
                    {
                        if (p == 0)
                            yield break;
                        int q0 = p;
                        var x = d.Leer(s, (int)Math.Min(B, fin - s) * 2048);
                        if (x.Length < 2048)
                        {
                            s = fin;
                            continue;
                        }
                        Quitar(x);
                        var y = new byte[b.Length - q0 + x.Length];
                        Buffer.BlockCopy(b, q0, y, 0, b.Length - q0);
                        Buffer.BlockCopy(x, 0, y, b.Length - q0, x.Length);
                        baseByte += q0;
                        s += x.Length / 2048;
                        b = y;
                        p = 0;
                        continue;
                    }
                    yield break;
                }
                if (id == 0xe0 || id == 0xbd)
                {
                    int h = b[p + 8];
                    long t = (b[p + 7] & 0x80) != 0 ? Pts(b, p + 9) : -1;
                    int i = p + 9 + h;
                    if (id == 0xe0)
                        yield return new Trozo(0, b[i..f], t, sec);
                    else if (f - i > 4)
                        yield return new Trozo(b[i + 3] == 0 ? 1 : 2, b[(i + 4)..f], t, sec);
                }
                p = f;
                continue;
            }
            // fin o hueco: buscar el siguiente paquete a sector
            long abs = baseByte + p;
            int salto = (int)(2048 - abs % 2048);
            int lim = 0;
            bool ok = false;
            while (p + salto + 2048 <= b.Length && lim < 16)
            {
                if (EsPaquete(b, p + salto))
                {
                    ok = true;
                    break;
                }
                salto += 2048;
                lim++;
            }
            if (!ok)
                yield break;
            p += salto;
        }
    }

    // Dónde empieza y termina cada video
    public static List<Entrada> Buscar(Disco d, long desde, long hasta, Action<double> prog = null)
    {
        var L = new List<Entrada>();
        long s = desde;
        long marca = -1;
        const int TR = 512;
        Entrada act = null;
        void Cerrar(long f)
        {
            if (act == null)
                return;
            act.Fin = (int)(f - act.Sector);
            if (act.Fin >= 64)
                L.Add(act);
            act = null;
        }
        while (s < hasta)
        {
            int cu = (int)Math.Min(TR, hasta - s);
            var b = d.Leer(s, cu * 2048);
            int n = b.Length / 2048;
            if (n == 0)
                break;
            prog?.Invoke((s - desde) / (double)Math.Max(1, hasta - desde));
            for (int k = 0; k < n; k++)
                if (Tapado(b, k * 2048, out bool ini))
                {
                    long q = s + k;
                    if (ini || act == null || q - marca > 64)
                    {
                        Cerrar(ini ? q : marca + 8);
                        act = new Entrada
                        {
                            Clase = "Video",
                            Sector = q,
                            Id = (uint)q | 0x80000000u,
                        };
                    }
                    marca = q;
                }
            s += n;
        }
        Cerrar(marca + 8);
        int m = 0;
        foreach (var e in L)
        {
            e.Nombre = $"Video {++m:000}";
            long a = -1;
            long z = -1;
            int au = 0;
            foreach (var t in Paquetes(d, e.Sector, Math.Min(e.Fin, 2048)))
            {
                if (t.Tipo == 0 && t.Pts >= 0)
                {
                    if (a < 0)
                        a = t.Pts;
                    z = Math.Max(z, t.Pts);
                }
                else if (t.Tipo > 0 && au == 0)
                    au = t.Tipo;
            }
            if (e.Fin > 2048)
            {
                long q = e.Sector + e.Fin - 1024;
                var b = d.Leer(q, 1024 * 2048);
                int k = 0;
                while (k * 2048 < b.Length && !Tapado(b, k * 2048, out _))
                    k++;
                foreach (var t in Paquetes(d, q + k, 1024 - k))
                    if (t.Tipo == 0 && t.Pts >= 0)
                        z = Math.Max(z, t.Pts);
            }
            e.Comp = au;
            e.Huesos = 0;
            e.Mallas = a >= 0 ? (int)((z - a) / 90 + 33) : 0;
            e.Tam = (int)Math.Min(int.MaxValue, (long)e.Fin * 2048);
        }
        return L;
    }

    public static string Tiempo(int ms) => $"{ms / 60000}:{ms / 1000 % 60:00}";

    // ---------- cuadros sueltos para la vista previa ----------
    public static (byte[] rgba, int w, int h, double seg)? Cuadro(Disco d, Entrada e, double frac)
    {
        long n = e.Fin;
        long ini = e.Sector + (long)(Math.Clamp(frac, 0, 0.985) * n);
        long t0 = -1;
        foreach (var t in Paquetes(d, e.Sector, Math.Min(n, 256)))
            if (t.Tipo == 0 && t.Pts >= 0)
            {
                t0 = t.Pts;
                break;
            }
        for (int intento = 0; intento < 4; intento++)
        {
            var b = d.Leer(ini, 512 * 2048);
            int k = 0;
            while ((k + 1) * 2048 <= b.Length && !Tapado(b, k * 2048, out _))
                k++;
            var m = new MemoryStream();
            long tp = -1;
            byte[] r = null;
            int w = 0;
            int h = 0;
            foreach (var t in Paquetes(d, ini + k, Math.Min(3072, e.Sector + n - ini - k)))
            {
                if (t.Tipo != 0)
                    continue;
                if (t.Pts >= 0)
                    tp = t.Pts;
                m.Write(t.Datos);
                if (m.Length > 400_000)
                {
                    var x = m.ToArray();
                    r = CuadroI.Decodificar(x, out w, out h);
                    if (r != null)
                        break;
                    if (m.Length > 4_000_000)
                        break;
                }
            }
            r ??= CuadroI.Decodificar(m.ToArray(), out w, out h);
            if (r != null)
                return (r, w, h, t0 >= 0 && tp >= 0 ? (tp - t0) / 90000.0 : 0);
            ini = Math.Max(e.Sector, ini - 1500 * (intento + 1));
            if (ini < e.Sector)
                break;
        }
        return null;
    }

    // ---------- sonido ----------
    // PCM de 16 bits, 48 kHz: 1024 muestras del canal izquierdo y luego 1024 del derecho
    static void Trenzar(byte[] a, int o, byte[] s)
    {
        for (int k = 0; k < 1024; k++)
        {
            s[k * 4] = a[o + k * 2];
            s[k * 4 + 1] = a[o + k * 2 + 1];
            s[k * 4 + 2] = a[o + 2048 + k * 2];
            s[k * 4 + 3] = a[o + 2048 + k * 2 + 1];
        }
    }

    public static bool Wav(Disco d, Entrada e, string ruta, Action<double> prog = null)
    {
        if (e.Comp != 1)
            return false;
        using var f = File.Create(ruta);
        using var w = new BinaryWriter(f);
        f.Position = 44;
        var r = new List<byte>();
        var o = new byte[4096];
        long tot = 0;
        foreach (var t in Paquetes(d, e.Sector, e.Fin))
        {
            if (t.Tipo != 1)
                continue;
            r.AddRange(t.Datos);
            if (r.Count >= 65536)
            {
                var a = r.ToArray();
                int i = 0;
                for (; i + 4096 <= a.Length; i += 4096)
                {
                    Trenzar(a, i, o);
                    f.Write(o);
                    tot += 4096;
                }
                r.Clear();
                r.AddRange(a[i..]);
                prog?.Invoke((t.Sector - e.Sector) / (double)e.Fin);
            }
        }
        {
            var a = r.ToArray();
            for (int i = 0; i + 4096 <= a.Length; i += 4096)
            {
                Trenzar(a, i, o);
                f.Write(o);
                tot += 4096;
            }
        }
        f.Position = 0;
        w.Write("RIFF"u8);
        w.Write((uint)(tot + 36));
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)2);
        w.Write(48000);
        w.Write(192000);
        w.Write((short)4);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write((uint)tot);
        return true;
    }

    // ---------- Matroska: el video tal como viene, sin recomprimir, con su sonido ----------
    static byte[] Id(uint id)
    {
        var l = new List<byte>();
        for (int k = 3; k >= 0; k--)
        {
            byte x = (byte)(id >> (8 * k));
            if (l.Count > 0 || x != 0)
                l.Add(x);
        }
        return l.ToArray();
    }

    static byte[] Lar(long n, int by = 0)
    {
        if (by == 0)
        {
            by = 1;
            while (by < 8 && n >= (1L << (7 * by)) - 1)
                by++;
        }
        var r = new byte[by];
        for (int k = 0; k < by; k++)
            r[by - 1 - k] = (byte)(n >> (8 * k));
        r[0] |= (byte)(0x80 >> (by - 1));
        return r;
    }

    static byte[] El(uint id, params byte[][] x)
    {
        int n = x.Sum(q => q.Length);
        var m = new MemoryStream();
        m.Write(Id(id));
        m.Write(Lar(n));
        foreach (var q in x)
            m.Write(q);
        return m.ToArray();
    }

    static byte[] U(uint id, ulong v)
    {
        int n = 1;
        while (n < 8 && v >> (8 * n) != 0)
            n++;
        var b = new byte[n];
        for (int k = 0; k < n; k++)
            b[n - 1 - k] = (byte)(v >> (8 * k));
        return El(id, b);
    }

    static byte[] Fl(uint id, double v)
    {
        var b = BitConverter.GetBytes(v);
        Array.Reverse(b);
        return El(id, b);
    }

    static byte[] Tx(uint id, string t) => El(id, System.Text.Encoding.UTF8.GetBytes(t));

    public static void Mkv(Disco d, Entrada e, string ruta, Action<double> prog = null)
    {
        using var f = File.Create(ruta);
        bool pcm = e.Comp == 1;
        f.Write(
            El(
                0x1A45DFA3,
                U(0x4286, 1),
                U(0x42F7, 1),
                U(0x42F2, 4),
                U(0x42F3, 8),
                Tx(0x4282, "matroska"),
                U(0x4287, 4),
                U(0x4285, 2)
            )
        );
        f.Write(Id(0x18538067));
        long posSeg = f.Position;
        f.Write(Lar(0, 8));
        long ini = f.Position;
        f.Write(new byte[80]); // se completan al final: tamaño e índice
        long posInfo = 0;
        long posTrk = 0;
        double fps = 30;
        bool cab = false;
        var cues = new List<(long t, long pos)>();
        double maxMs = 0;
        var buf = new MemoryStream();
        byte[] pend = Array.Empty<byte>();
        var au = new List<byte>();
        var aud = new List<byte>();
        long mues = 0;
        double gop = 0;
        int enGop = 0;
        long v0 = -1;
        long a0 = -1;
        long clT = -1;
        var cl = new MemoryStream();
        bool clave = false;
        long aOff = 0;
        void Vaciar()
        {
            if (clT < 0)
                return;
            if (clave)
                cues.Add((clT, f.Position - ini));
            f.Write(Id(0x1F43B675));
            var tc = U(0xE7, (ulong)clT);
            f.Write(Lar(tc.Length + cl.Length));
            f.Write(tc);
            cl.Position = 0;
            cl.CopyTo(f);
            cl = new MemoryStream();
            clT = -1;
        }
        void Bloque(int pista, double ms, byte[] x, bool key)
        {
            long t = (long)Math.Round(Math.Max(0, ms));
            if (clT < 0 || (pista == 1 && key && t - clT >= 400) || t - clT > 8000)
            {
                Vaciar();
                clT = t;
                clave = pista == 1 && key;
            }
            int rel = (int)Math.Clamp(t - clT, -32768, 32767);
            var h = new byte[] { (byte)(0x80 | pista), (byte)(rel >> 8), (byte)rel, (byte)(key ? 0x80 : 0) };
            cl.Write(Id(0xA3));
            cl.Write(Lar(h.Length + x.Length));
            cl.Write(h);
            cl.Write(x);
            maxMs = Math.Max(maxMs, ms);
        }
        void Sonido(bool todo)
        {
            if (!pcm || !cab)
                return;
            int i = 0;
            var a = CollectionsMarshal.AsSpan(aud);
            int n = a.Length / 4096;
            if (n == 0)
                return;
            var ar = a[..(n * 4096)].ToArray();
            for (; i < n; i++)
            {
                var o = new byte[4096];
                Trenzar(ar, i * 4096, o);
                Bloque(2, aOff + mues * 1000.0 / 48000, o, true);
                mues += 1024;
            }
            aud.RemoveRange(0, n * 4096);
        }
        // una unidad = todo lo que va de una imagen a la siguiente (con sus cabeceras delante)
        void Imagen(byte[] x)
        {
            int pi = -1;
            bool sec = false;
            bool gp = false;
            for (int i = 0; i + 6 < x.Length; i++)
                if (x[i] == 0 && x[i + 1] == 0 && x[i + 2] == 1)
                {
                    if (x[i + 3] == 0xb3)
                    {
                        sec = true;
                        if (!cab)
                            Cabecera(x, i);
                    }
                    else if (x[i + 3] == 0xb8)
                        gp = true;
                    else if (x[i + 3] == 0)
                    {
                        pi = i;
                        break;
                    }
                    i += 2;
                }
            if (pi < 0 || !cab)
                return;
            int tr = x[pi + 4] << 2 | x[pi + 5] >> 6;
            int ty = x[pi + 5] >> 3 & 7;
            if (gp || sec && ty == 1 && tr < enGop)
            {
                gop += enGop;
                enGop = 0;
            }
            enGop = Math.Max(enGop, tr + 1);
            Bloque(1, (gop + tr) * 1000 / fps, x, ty == 1);
        }
        void Cabecera(byte[] x, int i)
        {
            cab = true;
            int w = x[i + 4] << 4 | x[i + 5] >> 4;
            int h = (x[i + 5] & 15) << 8 | x[i + 6];
            int asp = x[i + 7] >> 4;
            fps = (x[i + 7] & 15) switch
            {
                1 => 24000 / 1001.0,
                2 => 24,
                3 => 25,
                4 => 30000 / 1001.0,
                5 => 30,
                6 => 50,
                7 => 60000 / 1001.0,
                8 => 60,
                _ => 30,
            };
            int dw =
                asp == 3 ? h * 16 / 9
                : asp == 2 ? h * 4 / 3
                : w;
            int fi = i + 4;
            while (
                fi + 4 < x.Length
                && !(x[fi] == 0 && x[fi + 1] == 0 && x[fi + 2] == 1 && (x[fi + 3] == 0xb8 || x[fi + 3] == 0))
            )
                fi++;
            var priv = x[i..fi];
            aOff = a0 >= 0 && v0 >= 0 ? (a0 - v0) / 90 : 0;
            posInfo = f.Position - ini;
            f.Write(
                El(
                    0x1549A966,
                    U(0x2AD7B1, 1000000),
                    Fl(0x4489, e.Mallas),
                    Tx(0x4D80, "Radiata Tools"),
                    Tx(0x5741, "alayonx4"),
                    Tx(0x7BA9, "Radiata Stories - " + e.Titulo)
                )
            );
            var vid = El(
                0xAE,
                U(0xD7, 1),
                U(0x73C5, 1),
                U(0x83, 1),
                U(0x9C, 0),
                Tx(0x86, "V_MPEG2"),
                U(0x23E383, (ulong)Math.Round(1e9 / fps)),
                El(0x63A2, priv),
                El(0xE0, U(0xB0, (ulong)w), U(0xBA, (ulong)h), U(0x54B0, (ulong)dw), U(0x54BA, (ulong)h))
            );
            var son = El(
                0xAE,
                U(0xD7, 2),
                U(0x73C5, 2),
                U(0x83, 2),
                U(0x9C, 0),
                Tx(0x86, "A_PCM/INT/LIT"),
                El(0xE1, Fl(0xB5, 48000), U(0x9F, 2), U(0x6264, 16))
            );
            posTrk = f.Position - ini;
            f.Write(pcm ? El(0x1654AE6B, vid, son) : El(0x1654AE6B, vid));
        }
        // adelanto: primeras marcas de tiempo de cada pista
        foreach (var t in Paquetes(d, e.Sector, Math.Min(e.Fin, 1024)))
        {
            if (t.Pts < 0)
                continue;
            if (t.Tipo == 0 && v0 < 0)
                v0 = t.Pts;
            if (t.Tipo == 1 && a0 < 0)
                a0 = t.Pts;
            if (v0 >= 0 && (a0 >= 0 || !pcm))
                break;
        }
        var acc = new byte[1 << 20];
        int na = 0;
        int busca = 0;
        bool hay = false;
        int ult = 0;
        foreach (var t in Paquetes(d, e.Sector, e.Fin))
        {
            if (t.Tipo == 1)
            {
                aud.AddRange(t.Datos);
                Sonido(false);
                continue;
            }
            if (t.Tipo != 0)
                continue;
            if (na + t.Datos.Length > acc.Length)
                Array.Resize(ref acc, Math.Max(acc.Length * 2, na + t.Datos.Length));
            t.Datos.CopyTo(acc, na);
            na += t.Datos.Length;
            while (busca + 4 <= na)
            {
                int k = acc.AsSpan(busca, na - busca).IndexOf(new byte[] { 0, 0, 1 });
                if (k < 0)
                {
                    busca = Math.Max(busca, na - 2);
                    break;
                }
                k += busca;
                if (k + 4 > na)
                {
                    busca = k;
                    break;
                }
                int c = acc[k + 3];
                if (c == 0xb3 || c == 0xb8 || c == 0) // empieza algo nuevo si ya había una imagen completa
                {
                    if (hay)
                    {
                        Imagen(acc.AsSpan(ult, k - ult).ToArray());
                        hay = false;
                        Buffer.BlockCopy(acc, k, acc, 0, na - k);
                        na -= k;
                        k = 0;
                        ult = 0;
                    }
                    if (c == 0)
                    {
                        hay = true;
                    }
                }
                busca = k + 3;
            }
            prog?.Invoke((t.Sector - e.Sector) / (double)e.Fin);
        }
        if (hay)
            Imagen(acc.AsSpan(0, na).ToArray());
        Sonido(true);
        Vaciar();
        if (!cab)
            throw new Exception("no se encontró la cabecera del video");
        long posCue = f.Position - ini;
        f.Write(
            El(
                0x1C53BB6B,
                cues.Select(q => El(0xBB, U(0xB3, (ulong)q.t), El(0xB7, U(0xF7, 1), U(0xF1, (ulong)q.pos)))).ToArray()
            )
        );
        long fin = f.Position;
        byte[] S(uint id, long pos) =>
            El(
                0x4DBB,
                El(0x53AB, Id(id)),
                El(0x53AC, Enumerable.Range(0, 8).Select(k => (byte)(pos >> (56 - 8 * k))).ToArray())
            );
        var sh = El(0x114D9B74, S(0x1549A966, posInfo), S(0x1654AE6B, posTrk), S(0x1C53BB6B, posCue));
        f.Position = posSeg;
        f.Write(Lar(fin - ini, 8));
        f.Write(sh);
        int hueco = 80 - sh.Length;
        f.Write(new byte[] { 0xEC });
        f.Write(Lar(hueco - 2, 1));
    }
}
