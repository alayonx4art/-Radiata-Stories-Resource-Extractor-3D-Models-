using System.Text;

namespace RadiataTools;

// Bloque SLZ dentro de un elemento
public class Bloque
{
    public int Off;
    public string Tag; // primeras letras de los datos: FPS, FAS, RCAD…
    public int Tam;
}

public class Elemento
{
    public long Sector;
    public int Ini;
    public int Fin;
    public uint Id;
    public int Tipo;
    public List<Bloque> Bloques = new();
    public string Nombre;
    public string Clase; // Personaje / Objeto / Escenario
    static readonly HashSet<string> Otros = new() { "Kods", "RCAD", "RBAD", "RTA", "FAS", "RLF2", "RMF1", "SEQW", "?" };

    /// El bloque con las mallas: el más grande que no sea animación, sonido ni datos (empieza con FPS, RMAC, TGIL, XBDC, PCDC…)
    public Bloque Principal() =>
        Bloques
            .Where(b => !Otros.Contains(b.Tag) && b.Tag.Length >= 3 && b.Tam > 256)
            .OrderByDescending(b => b.Tam)
            .FirstOrDefault();

    public bool Tiene(string t) => Bloques.Any(b => b.Tag == t);
}

// Recorre el disco buscando paquetes Kods alineados a sector
public static class Indice
{
    static bool EsKods(byte[] b, int i) =>
        i + 8 <= b.Length && b[i] == 'K' && b[i + 1] == 'o' && b[i + 2] == 'd' && b[i + 3] == 's';

    public static List<Elemento> Recorrer(Disco d, Action<double> prog = null)
    {
        var res = new List<Elemento>();
        long n = d.Sectores;
        const int TR = 2048;
        long s = d.BaseSector;
        // primero localizar inicios de paquete
        var inicios = new List<long>();
        while (s < n)
        {
            int cuantos = (int)Math.Min(TR, n - s);
            var b = d.Leer(s, cuantos * 2048);
            for (int k = 0; k < cuantos; k++)
                if (EsKods(b, k * 2048))
                    inicios.Add(s + k);
            s += cuantos;
            prog?.Invoke(0.7 * (s - d.BaseSector) / (double)(n - d.BaseSector));
        }
        long saltar = -1;
        int c = 0;
        foreach (long ps in inicios)
        {
            c++;
            prog?.Invoke(0.7 + 0.3 * c / inicios.Count);
            if (ps < saltar)
                continue;
            long sig = c < inicios.Count ? inicios[c] : n; // un paquete nunca pasa del inicio del siguiente
            var cab = d.Leer(ps, 2048);
            int cnt = BitConverter.ToUInt16(cab, 4);
            int ver = BitConverter.ToUInt16(cab, 6);
            if (ver == 0x2002 && cnt >= 2 && cnt < 200)
            {
                int bas = 16 + 8 * (cnt - 1);
                int fin = bas + (int)BitConverter.ToUInt32(cab, 8 + 4 * (cnt - 1)) * 4;
                if (fin <= 0 || fin > 64 << 20)
                    continue;
                var blob = d.Leer(ps, fin);
                for (int k = 0; k < cnt - 1; k++)
                {
                    int a = bas + (k == 0 ? 0 : (int)BitConverter.ToUInt32(blob, 8 + 4 * k)) * 4;
                    int e = bas + (int)BitConverter.ToUInt32(blob, 12 + 4 * k) * 4;
                    uint id = BitConverter.ToUInt32(blob, 12 + 4 * (cnt - 1) + 4 * k);
                    if (a < 0 || e > blob.Length || e <= a)
                        continue;
                    var el = new Elemento
                    {
                        Sector = ps,
                        Ini = a,
                        Fin = e,
                        Id = id,
                        Tipo = BitConverter.ToUInt16(blob, a + 4) | (BitConverter.ToUInt16(blob, a + 6) << 16),
                    };
                    BuscarBloques(blob, a, e, el.Bloques);
                    if (el.Bloques.Count > 0)
                        res.Add(el);
                }
                saltar = ps + (fin + 2047) / 2048;
            }
            else if (ver == 0x2006)
            {
                // paquete suelto (personaje u objeto fuera de un 0x2002)
                var blob = d.Leer(ps, (int)Math.Min(16 << 20, (sig - ps) * 2048));
                var el = new Elemento
                {
                    Sector = ps,
                    Ini = 0,
                    Id = 0x80000000u | (uint)(ps & 0x7fffffff),
                    Tipo = cnt | (ver << 16),
                };
                el.Fin = Math.Min(blob.Length, BuscarBloques(blob, 0, blob.Length, el.Bloques, true));
                if (el.Principal() != null)
                    res.Add(el);
                saltar = ps + (el.Fin + 2047) / 2048;
            }
            else if (ver != 0x12 && ver != 0x4)
            {
                // paquete de mapa u otro: tomar hasta 8 MB y seguir la cadena SLZ
                var blob = d.Leer(ps, (int)Math.Min(16 << 20, (sig - ps) * 2048));
                var el = new Elemento
                {
                    Sector = ps,
                    Ini = 0,
                    Id = 0,
                    Tipo = cnt | (ver << 16),
                };
                el.Fin = BuscarBloques(blob, 0, blob.Length, el.Bloques, true);
                if (el.Principal() != null)
                    res.Add(el);
            }
        }
        return res;
    }

    // Recorre bloques SLZ consecutivos; devuelve dónde terminó
    public static int BuscarBloques(byte[] b, int a, int e, List<Bloque> L, bool parar = false)
    {
        int i = a;
        int falla = 0;
        while (i <= e - 16)
        {
            if (Slz.EsSlz(b, i))
            {
                int cs = BitConverter.ToInt32(b, i + 4);
                int us = BitConverter.ToInt32(b, i + 8);
                if (
                    cs > 0
                    && us > 0
                    && cs < 0x2000000
                    && us < 0x4000000
                    && i + 16 + cs <= b.Length
                    && (b[i + 3] != 0 || cs == us)
                )
                {
                    var pk = Slz.Descomprimir(b, i, 16);
                    string tag = pk != null && pk.Length >= 4 ? Encoding.ASCII.GetString(pk, 0, 4).TrimEnd('\0') : "?";
                    L.Add(
                        new Bloque
                        {
                            Off = i,
                            Tag = tag,
                            Tam = us,
                        }
                    );
                    i = (i + 16 + cs + 3) & ~3;
                    falla = 0;
                    continue;
                }
            }
            i += 4;
            if (parar && L.Count > 0 && ++falla > 4096)
                return i;
        }
        return i;
    }
}
