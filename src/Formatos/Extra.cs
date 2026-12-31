using System.Text;

namespace RadiataTools;

// Lo que no son modelos (imágenes sueltas y videos) y la separación de los efectos especiales
public static class Extra
{
    const string Version = "RadiataTools extra v2.6";

    static string Ruta(Disco d) =>
        Path.Combine(
            Catalogo.Carpeta,
            $"{Exportar.Limpio(Path.GetFileNameWithoutExtension(d.Ruta))}_{d.Largo}_extra.idx"
        );

    static string Clave(Entrada e) => $"{e.Sector}:{e.Ini}:{e.OffBloque}";

    public static void Completar(Disco d, List<Entrada> L, bool forzar, Action<string, double> prog)
    {
        var ef = new HashSet<string>();
        List<Entrada> ot = null;
        var r = Ruta(d);
        if (!forzar)
            try
            {
                if (File.Exists(r))
                {
                    var l = File.ReadAllLines(r, Encoding.UTF8);
                    if (l.Length > 0 && l[0] == Version)
                    {
                        ot = new();
                        foreach (var x in l.Skip(1))
                        {
                            var p = x.Split('\t');
                            if (p[0] == "E")
                                ef.Add(p[1]);
                            else if (p.Length >= 10)
                                ot.Add(
                                    new Entrada
                                    {
                                        Clase = p[0],
                                        Id = uint.Parse(p[1]),
                                        Sector = long.Parse(p[2]),
                                        Fin = int.Parse(p[3]),
                                        OffBloque = int.Parse(p[4]),
                                        Tam = int.Parse(p[5]),
                                        Comp = int.Parse(p[6]),
                                        Mallas = int.Parse(p[7]),
                                        Interno = p[8],
                                        Nombre = p[9],
                                    }
                                );
                        }
                    }
                }
            }
            catch
            {
                ot = null;
                ef.Clear();
            }
        if (ot == null)
        {
            int n = 0;
            var ca = L.Where(e => e.Clase is "Objeto" or "Personaje" or "Criatura").ToList();
            foreach (var e in ca)
            {
                if (++n % 16 == 0)
                    prog?.Invoke("Separando los efectos…", 0.4 * n / ca.Count);
                try
                {
                    if (EsEfecto(d, e, out bool nada))
                        ef.Add((nada ? "-" : "") + Clave(e));
                }
                catch { }
            }
            // imágenes y videos están antes del primer paquete de modelos
            long fin = L.Count > 0 ? L.Min(e => e.Sector) : d.Sectores;
            ot = Imagenes(d, d.BaseSector, fin, p => prog?.Invoke("Buscando imágenes…", 0.4 + 0.3 * p), out var zona);
            ot.AddRange(Video.Buscar(d, zona.a, zona.b, p => prog?.Invoke("Buscando videos…", 0.7 + 0.3 * p)));
            try
            {
                Directory.CreateDirectory(Catalogo.Carpeta);
                var sb = new StringBuilder(Version + "\n");
                foreach (var x in ef)
                    sb.Append("E\t").Append(x).Append('\n');
                foreach (var e in ot)
                    sb.Append(
                            string.Join(
                                '\t',
                                e.Clase,
                                e.Id,
                                e.Sector,
                                e.Fin,
                                e.OffBloque,
                                e.Tam,
                                e.Comp,
                                e.Mallas,
                                e.Interno.Replace('\t', ' '),
                                e.Nombre
                            )
                        )
                        .Append('\n');
                File.WriteAllText(r, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
        L.RemoveAll(e => ef.Contains("-" + Clave(e)));
        foreach (var e in L)
            if (ef.Contains(Clave(e)))
                e.Clase = "Efecto";
        L.AddRange(ot);
        Nombres.Poner(d, L);
    }

    // un efecto está hecho sobre todo de piezas que suman o restan luz; en el disco del juego, además, vienen juntos en una zona
    static bool EsEfecto(Disco d, Entrada e, out bool nada)
    {
        nada = false;
        bool zona = d.Largo == 4600791040 && e.Sector is >= 1852800 and < 1858500;
        var M = Personaje.Leer(Catalogo.Bloque(d, e), false);
        double t = M.Partes.Sum(p => p.F.Count);
        double l = M.Partes.Where(p => p.Mezcla >= 2).Sum(p => p.F.Count);
        double op = M.Partes.Where(p => p.Mezcla == 0).Sum(p => p.F.Count);
        if (zona && e.Clase == "Objeto")
        {
            nada = t == 0;
            return true;
        }
        if (t == 0)
            return false;
        return e.Clase == "Objeto" ? l / t >= 0.6 : zona && op == 0; // un personaje transparente (un fantasma) sigue siendo personaje
    }

    static List<Entrada> Imagenes(Disco d, long desde, long hasta, Action<double> prog, out (long a, long b) zona)
    {
        var L = new List<Entrada>();
        const int TR = 256;
        long va = -1;
        long vb = -1;
        int m = 0;
        for (long s = desde; s < hasta; s += TR)
        {
            if ((s - desde) / TR % 64 == 0)
                prog?.Invoke((s - desde) / (double)(hasta - desde));
            var c = d.Leer(s, 2048);
            if (c.Length < 2048)
                break;
            int cu = (int)Math.Min(TR, hasta - s);
            // relleno del disco: se salta sin leerlo completo
            bool vacio = c.AsSpan(1).SequenceEqual(c.AsSpan(0, 2047));
            if (vacio)
            {
                var u = d.Leer(s + cu - 1, 2048);
                var mi = d.Leer(s + cu / 2, 2048);
                if (u.AsSpan().SequenceEqual(c) && mi.AsSpan().SequenceEqual(c))
                    continue;
            }
            var b = d.Leer(s, cu * 2048 + (1 << 21));
            for (int k = 0; k < cu && (k + 1) * 2048 <= b.Length; k++)
            {
                int i = k * 2048;
                if (Video.Tapado(b, i, out _))
                {
                    if (va < 0)
                        va = s + k;
                    vb = s + k + 16;
                }
                while (Slz.EsSlz(b, i))
                {
                    int cs = BitConverter.ToInt32(b, i + 4);
                    int us = BitConverter.ToInt32(b, i + 8);
                    if (cs <= 0 || us < 64 || us > 16 << 20 || i + 16 + cs > b.Length)
                        break;
                    byte[] q;
                    try
                    {
                        q = Slz.Descomprimir(b, i, 16);
                    }
                    catch
                    {
                        break;
                    }
                    if (q != null && q.Length >= 4 && q[0] == 'F' && q[1] == 'I' && q[2] == 'S' && q[3] == 0)
                        try
                        {
                            var o = Slz.Descomprimir(b, i);
                            var ts = Fis.Leer(o, 0, o.Length);
                            if (ts.Count > 0 && ts.Any(t => !t.Vacia))
                            {
                                m++;
                                string nm =
                                    new string(
                                        Enumerable
                                            .Range(0x14, 4)
                                            .Select(z => (char)o[z])
                                            .Where(z => char.IsAsciiLetterOrDigit(z))
                                            .ToArray()
                                    ) + $"_{BitConverter.ToUInt32(o, 0x18) & 0xffffff:X4}";
                                L.Add(
                                    new Entrada
                                    {
                                        Clase = "Imagen",
                                        Id = (uint)(s + k) | 0x80000000u,
                                        Sector = s + k,
                                        Fin = i - k * 2048 + 16 + cs,
                                        OffBloque = i - k * 2048,
                                        Tam = us,
                                        Comp = cs,
                                        Interno = nm,
                                        Nombre = $"Imagen {m:000}  {ts[0].W}×{ts[0].H}",
                                    }
                                );
                            }
                        }
                        catch { }
                    int g = (i + 16 + cs + 3) & ~3;
                    if (g + 16 > b.Length || !Slz.EsSlz(b, g))
                        break;
                    i = g;
                }
            }
        }
        zona = (va < 0 ? 0 : va, vb < 0 ? 0 : vb);
        return L;
    }

    public static List<Textura> Abrir(Disco d, Entrada e)
    {
        var o = Slz.Descomprimir(d.Leer(e.Sector, e.Fin + 64), e.OffBloque);
        var r = Fis.Leer(o, 0, o.Length);
        int k = 0;
        foreach (var t in r)
        {
            t.Nombre = e.Interno + (k > 0 ? $"_p{k + 1}" : "");
            k++;
        }
        var v = r.Where(t => !t.Vacia).ToList();
        return v.Count > 0 ? v : r;
    }
}
