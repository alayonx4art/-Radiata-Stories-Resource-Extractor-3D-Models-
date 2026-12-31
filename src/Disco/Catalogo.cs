using System.Text;

namespace RadiataTools;

public class Entrada
{
    public string Clase;
    public uint Id;
    public long Sector;
    public int Ini;
    public int Fin;
    public int OffBloque;
    public int Tam;
    public int Comp;
    public int Huesos;
    public int Mallas;
    public int Formas;
    public int Pagina; // en el Libro de Amigos, 0 si no sale
    public string Interno = "";
    public string Nombre = "";
    public string Codigo =>
        Clase == "Escenario" ? $"S{Sector}"
        : Id >= 0x80000000u ? $"S{Id & 0x7fffffff}"
        : $"{Id & 0xffff:X4}" + ((Id >> 16) > 1 ? $"-{Id >> 16}" : "");
    public string Titulo =>
        Nombre.Length > 0 ? Nombre
        : Interno.Length > 0 ? Interno
        : "sin nombre";

    public string Texto() => $"{Codigo} {Interno} {Nombre}" + (Pagina > 0 ? $" #{Pagina}" : "");
}

public static class Catalogo
{
    const string Version = "RadiataTools indice v2.3";

    // nombre interno -> nombre en el juego (solo los identificados)
    static readonly Dictionary<string, string> Conocidos = new()
    {
        { "ridomina", "Ridley Silverlake" },
        { "gantz", "Ganz Rothschild" },
    };
    public static string Carpeta =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RadiataTools");

    static string RutaCache(Disco d) =>
        Path.Combine(Carpeta, $"{Exportar.Limpio(Path.GetFileNameWithoutExtension(d.Ruta))}_{d.Largo}_v2.idx");

    public static List<Entrada> Cargar(Disco d)
    {
        var r = RutaCache(d);
        if (!File.Exists(r))
            return null;
        try
        {
            var l = File.ReadAllLines(r, Encoding.UTF8);
            if (l.Length < 2 || l[0] != Version)
                return null;
            var L = new List<Entrada>();
            foreach (var x in l.Skip(1))
            {
                var p = x.Split('\t');
                if (p.Length < 13)
                    continue;
                L.Add(
                    new Entrada
                    {
                        Clase = p[0],
                        Id = uint.Parse(p[1]),
                        Sector = long.Parse(p[2]),
                        Ini = int.Parse(p[3]),
                        Fin = int.Parse(p[4]),
                        OffBloque = int.Parse(p[5]),
                        Tam = int.Parse(p[6]),
                        Comp = int.Parse(p[7]),
                        Huesos = int.Parse(p[8]),
                        Mallas = int.Parse(p[9]),
                        Formas = int.Parse(p[10]),
                        Interno = p[11],
                        Nombre = p[12],
                    }
                );
            }
            return L.Count > 0 ? L : null;
        }
        catch
        {
            return null;
        }
    }

    static void Guardar(Disco d, List<Entrada> L)
    {
        try
        {
            Directory.CreateDirectory(Carpeta);
            var sb = new StringBuilder(Version + "\n");
            foreach (var e in L)
                sb.Append(
                        string.Join(
                            '\t',
                            e.Clase,
                            e.Id,
                            e.Sector,
                            e.Ini,
                            e.Fin,
                            e.OffBloque,
                            e.Tam,
                            e.Comp,
                            e.Huesos,
                            e.Mallas,
                            e.Formas,
                            e.Interno.Replace('\t', ' '),
                            e.Nombre
                        )
                    )
                    .Append('\n');
            File.WriteAllText(RutaCache(d), sb.ToString(), Encoding.UTF8);
        }
        catch { }
    }

    public static List<Entrada> Crear(Disco d, Action<string, double> prog)
    {
        var els = Indice.Recorrer(d, p => prog?.Invoke("Buscando paquetes en el disco…", p * 0.5));
        var L = new List<Entrada>();
        var vistos = new HashSet<uint>();
        int n = 0;
        int mapas = 0;
        var huellas = new HashSet<string>();
        foreach (var e in els)
        {
            n++;
            if (n % 8 == 0)
                prog?.Invoke("Revisando modelos y escenarios…", 0.5 + 0.5 * n / els.Count);
            try
            {
                var b = e.Principal();
                if (b == null)
                    continue;
                bool suelto = e.Id == 0;
                if (!suelto && !vistos.Add(e.Id))
                    continue;
                var blob = d.Leer(e.Sector, e.Fin);
                if (b.Off + 16 > blob.Length)
                    continue;
                var o = Slz.Descomprimir(blob, b.Off);
                if (o == null)
                    continue;
                var R = Personaje.Resumen(o);
                if (R.fps == 0)
                    continue;
                if (!huellas.Add(o.Length + Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(o))))
                    continue; // copia idéntica en otra parte del disco
                var x = new Entrada
                {
                    Id = e.Id,
                    Sector = e.Sector,
                    Ini = e.Ini,
                    Fin = Math.Min(e.Fin, blob.Length),
                    OffBloque = b.Off,
                    Tam = o.Length,
                    Comp = BitConverter.ToInt32(blob, b.Off + 4),
                    Huesos = R.piel,
                    Mallas = R.fps,
                    Formas = R.formas,
                    Interno = R.nombre ?? "",
                };
                if (suelto)
                {
                    mapas++;
                    x.Clase = "Escenario";
                    x.Interno = "";
                    x.Nombre = $"Escenario {mapas:000}";
                }
                else
                {
                    x.Clase =
                        R.piel >= 12 && R.cabeza && (R.formas > 0 || Contiene(o, "Weapon") || Contiene(o, "HandBox"))
                            ? "Personaje"
                        : R.piel > 0 ? "Criatura"
                        : "Objeto";
                    if (Conocidos.TryGetValue(x.Interno, out var nm))
                        x.Nombre = nm;
                }
                L.Add(x);
            }
            catch { }
        }
        Guardar(d, L);
        prog?.Invoke("Listo", 1);
        return L;
    }

    public static byte[] Bloque(Disco d, Entrada e) => Slz.Descomprimir(d.Leer(e.Sector, e.Fin), e.OffBloque);

    // los monstruos con esqueleto de persona traen la cabeza pegada al suelo; ahí no aplica la prueba de "acostado"
    static bool Humano(Escena es, (float x, float y, float z) c, (float x, float y, float z) p)
    {
        float t = 0;
        foreach (var q in es.Piezas.Where(q => !q.Oculta && q.P.Length > 0))
            for (int k = 0; k < 3; k++)
            {
                float a = 1e9f;
                float b = -1e9f;
                for (int i = k; i < q.P.Length; i += 3)
                {
                    a = Math.Min(a, q.P[i]);
                    b = Math.Max(b, q.P[i]);
                }
                t = Math.Max(t, b - a);
            }
        return MathF.Sqrt((c.x - p.x) * (c.x - p.x) + (c.y - p.y) * (c.y - p.y) + (c.z - p.z) * (c.z - p.z))
            > 0.35f * t;
    }

    // busca señales de que un modelo no se armó bien; lista vacía = todo en orden
    public static List<string> Revisar(Entrada e, Escena es)
    {
        var r = new List<string>();
        int piel = es.Huesos.Count(h => h.Piel);
        if (es.Piezas.Count == 0 && !es.Avisos.Any(a => a.Contains("vacío")))
            r.Add("no tiene mallas");
        bool efecto = es.Piezas.Count > 0 && es.Piezas.All(p => p.Mezcla > 0);
        if (e.Clase != "Escenario" && !efecto && e.Huesos > 3 && piel < e.Huesos * 0.8)
            r.Add($"esqueleto incompleto ({piel} de {e.Huesos} huesos con piel)");
        if (e.Formas > 0 && es.Formas.Count == 0)
            r.Add("se perdieron las expresiones");
        var ft = es.Avisos.Where(a => a.Contains("textura")).Distinct().ToList();
        if (ft.Count > 0)
            r.Add(
                "falta alguna textura ["
                    + string.Join(", ", ft.Take(4).Select(a => a.Split(':')[0]))
                    + (ft.Count > 4 ? $" y {ft.Count - 4} más" : "")
                    + "]"
            );
        if (es.Avisos.Any(a => a.Contains("peso")))
            r.Add("pesos fuera de la tabla");
        if (e.Clase == "Personaje" && !efecto)
        {
            (float x, float y, float z)? P(string n)
            {
                var h = es.Huesos.FirstOrDefault(h => h.Nombre == n);
                if (h == null)
                    return null;
                var (x, y, z) = h.Mundo.T;
                return ((float)x, (float)y, (float)z);
            }
            var c = P("Bip01 Head");
            var a = P("Bip01 L Foot");
            var b = P("Bip01 R Foot");
            if (c == null)
                r.Add("sin hueso de cabeza");
            else if (
                a != null
                && b != null
                && c.Value.y - (a.Value.y + b.Value.y) / 2 < 0.35f
                && Humano(es, c.Value, a.Value)
            )
                r.Add("está acostado o de cabeza");
            var cara = es.Piezas.Where(p => p.DP.Count > 0 && p.P.Length > 0).ToList();
            var cabezas = es
                .Huesos.Where(h =>
                {
                    for (var q = h; q != null; q = q.Padre >= 0 ? es.Huesos[q.Padre] : null)
                        if (q.Nombre.Contains("Head"))
                            return true;
                    return false;
                })
                .ToList();
            if (c != null && cara.Count > 0)
            {
                float x0 = 1e9f;
                float x1 = -1e9f;
                float y0 = 1e9f;
                float y1 = -1e9f;
                float z0 = 1e9f;
                float z1 = -1e9f;
                foreach (var p in cara)
                    for (int i = 0; i < p.P.Length; i += 3)
                    {
                        x0 = Math.Min(x0, p.P[i]);
                        x1 = Math.Max(x1, p.P[i]);
                        y0 = Math.Min(y0, p.P[i + 1]);
                        y1 = Math.Max(y1, p.P[i + 1]);
                        z0 = Math.Min(z0, p.P[i + 2]);
                        z1 = Math.Max(z1, p.P[i + 2]);
                    }
                float m = 0.12f;
                if (
                    !cabezas.Any(h =>
                    {
                        var (x, y, z) = h.Mundo.T;
                        return x >= x0 - m && x <= x1 + m && y >= y0 - m && y <= y1 + m && z >= z0 - m && z <= z1 + m;
                    })
                )
                    r.Add("la cara no está en la cabeza");
            }
        }
        return r;
    }

    static bool Contiene(byte[] o, string t) => o.AsSpan().IndexOf(Encoding.ASCII.GetBytes(t)) >= 0;

    public static Escena Abrir(Disco d, Entrada e)
    {
        var o = Slz.Descomprimir(d.Leer(e.Sector, e.Fin), e.OffBloque);
        bool mapa = e.Clase == "Escenario";
        var es = Escena.DeMalla(Personaje.Leer(o, mapa), mapa);
        es.Nombre =
            mapa ? $"escenario_{e.Sector}"
            : e.Interno.Length > 0 ? e.Interno
            : $"modelo_{e.Codigo}";
        return es;
    }
}
