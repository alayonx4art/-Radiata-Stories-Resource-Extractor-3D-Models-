using System.Numerics;
using System.Text;

namespace RadiataTools;

// Registro de la jerarquía: hueso, malla, piel o expresión
public class Nodo
{
    public int Id;
    public int Padre;
    public int Dato; // posición de su malla, piel o expresión
    public int Tipo; // 1 malla, 9 hueso, 0x40 piel, 0x41 expresión
    public string Nombre;
    public List<int> Hijos = new();
    public M4 L; // transformación respecto al padre
    public M4 O; // segunda transformación, propia del nodo
    public M4 Mundo;
    public bool Piel;
}

// Expresión de la cara: cuánto se mueve cada vértice
public class Forma
{
    public string Nombre;
    public Vector3[] D;
    public Vector3[] Dn;
}

// Trozo de malla con una sola textura
public class ParteM
{
    public string Nombre;
    public Textura Tex;
    public int Nodo;
    public List<Vector3> V = new(); // vértices
    public List<Vector3> N = new(); // normales
    public List<Vector2> Uv = new();
    public List<uint> Col = new(); // color por vértice
    public List<int> F = new(); // triángulos, tres índices por cara
    public List<List<(int nodo, float w)>> W = new(); // pesos
    public List<Forma> Formas = new();
    public bool Sombra;
    public bool Arma;
    public bool SinTextura;
    public bool Copia;
    public int Mezcla; // 0 opaco, 1 transparente, 2 brillo que suma luz, 3 sombra que la resta
}

public class Malla
{
    public string Nombre;
    public List<Nodo> Nodos = new();
    public List<ParteM> Partes = new();
    public List<Textura> Texturas = new();
    public int FormasCara;
    public List<string> Avisos = new();
}

// Un bloque del juego: mallas (FPS), formas y piel (MODI), texturas (FIS) y la tabla de nodos que lo une todo
public static class Personaje
{
    static uint U32(byte[] o, int i) => BitConverter.ToUInt32(o, i);

    static float F(byte[] o, int i) => BitConverter.ToSingle(o, i);

    static bool Marca(byte[] o, int p, out int cab, out int tam)
    {
        cab = tam = 0;
        if (p + 0x90 > o.Length)
            return false;
        uint v = U32(o, p);
        cab = (int)(v >> 16);
        tam = (int)(v & 0xffff);
        if (cab < 0x90 || cab > 0x200 || (cab & 3) != 0 || tam < cab + 16 || p + tam > o.Length)
            return false;
        for (int k = 0; k < 16; k++)
        {
            byte c = o[p + cab + k];
            if (c == 0)
                break;
            if (c < 32 || c == 127 || c == 0x80 || c == 0xA0 || c > 0xFC)
                return false;
        }
        return true;
    }

    static readonly byte[] Cola = { 0xCE, 0xDF, 0xC6, 0xB0, 0xC3, 0xB0, 0xD9 }; // "ponytail" en katakana de medio ancho

    public static string Texto(byte[] o, int p, int n)
    {
        var sb = new StringBuilder();
        for (int k = 0; k < n; k++)
        {
            if (k + Cola.Length <= n && o.AsSpan(p + k, Cola.Length).SequenceEqual(Cola))
            {
                sb.Append("Ponytail");
                k += Cola.Length - 1;
                continue;
            }
            byte c = o[p + k];
            if (c < 0x80)
                sb.Append((char)c);
            else if (c >= 0xA1 && c <= 0xDF)
                sb.Append((char)(0xFF61 + c - 0xA1));
            else
                sb.Append('_');
        }
        return sb.ToString();
    }

    static M4 Trs(byte[] o, int p)
    {
        var m = M4.Quat(-F(o, p), -F(o, p + 4), -F(o, p + 8), F(o, p + 12), F(o, p + 16), F(o, p + 20), F(o, p + 24));
        for (int c = 0; c < 3; c++)
        {
            float s = F(o, p + 32 + 4 * c);
            for (int r = 0; r < 3; r++)
                m[r, c] *= s;
        }
        return m;
    }

    // lista de registros seguidos a partir de p
    static List<(int p, int cab, int tam)> Cadena(byte[] o, int p)
    {
        var L = new List<(int, int, int)>();
        while (Marca(o, p, out int c, out int t))
        {
            L.Add((p, c, t));
            p += t;
        }
        return L;
    }

    // Cada registro trae a su padre y la lista de sus hijos. Si la numeración es la buena, ambos coinciden.
    static int Acuerdo(byte[] o, List<(int p, int cab, int tam)> L, int bas)
    {
        int ok = 0;
        for (int i = 0; i < L.Count; i++)
        for (int q = L[i].p + L[i].cab + 16; q + 4 <= L[i].p + L[i].tam; q += 4)
        {
            long h = U32(o, q);
            long j = h - bas;
            if (h > 0 && j >= 0 && j < L.Count && j != i)
                ok += U32(o, L[(int)j].p + 4) == i + bas ? 1 : -1;
        }
        return ok;
    }

    public static List<Nodo> Nodos(byte[] o)
    {
        var res = new List<Nodo>();
        var inicios = new List<int>();
        foreach (var raiz in new[] { "Root\0", "MoveBox\0" })
            for (
                int a = IndexOf(o, Encoding.ASCII.GetBytes(raiz), 0);
                a >= 0;
                a = IndexOf(o, Encoding.ASCII.GetBytes(raiz), a + 1)
            )
                foreach (int c in new[] { 0x90, 0xC0 })
                    if (a >= c && Marca(o, a - c, out int c0, out _) && c0 == c)
                        inicios.Add(a - c);
        if (inicios.Count == 0)
        {
            // sin nombre conocido: la cadena de nodos más larga
            int mejor = 0;
            int ini = -1;
            for (int p = 0; p < o.Length - 0xa0; p += 4)
            {
                if ((U32(o, p) >> 16) != 0x90 || U32(o, p + 4) != 0)
                    continue;
                int n = Cadena(o, p).Count;
                if (n > mejor)
                {
                    mejor = n;
                    ini = p;
                    if (n > 3)
                        break;
                }
            }
            if (ini < 0)
                return res;
            inicios.Add(ini);
        }
        // la tabla puede empezar antes del nodo encontrado: retroceder mientras haya registros pegados
        for (int k = 0; k < inicios.Count; k++)
        for (int paso = 0; paso < 2000; paso++)
        {
            int p = inicios[k];
            int ant = -1;
            for (int q = p - 0xA0; q >= 0 && q >= p - 0x1000; q -= 4)
                if (Marca(o, q, out _, out int t) && q + t == p && U32(o, q + 4) < 4096)
                {
                    ant = q;
                    break;
                }
            if (ant < 0)
                break;
            inicios[k] = ant;
        }
        List<(int p, int cab, int tam)> T = null;
        int bas = 1;
        int nota = int.MinValue;
        foreach (int ini in inicios.Distinct())
        {
            var L = Cadena(o, ini);
            bool raiz = L.Count > 0 && Encoding.ASCII.GetString(o, L[0].p + L[0].cab, 5) == "Root\0";
            for (int b = 0; b <= 64; b++)
            {
                int v = Acuerdo(o, L, b) * 4 + L.Count + (b == (raiz ? 0 : 1) ? 1 : 0);
                if (v > nota)
                {
                    nota = v;
                    T = L;
                    bas = b;
                }
                if (raiz && b == 0 && v > L.Count * 2)
                    break;
            }
        }
        if (T == null)
            return res;
        for (int k = 1; k < bas; k++)
            res.Add(
                new Nodo
                {
                    Id = k,
                    Tipo = 0,
                    Nombre = "",
                    L = M4.I(),
                    O = M4.I(),
                }
            );
        for (int i = 0; i < T.Count; i++)
        {
            if (i + bas == 0)
                continue; // la raíz es el nodo 0
            var (p, cab, _) = T[i];
            int z = 0;
            while (z < 16 && o[p + cab + z] != 0)
                z++;
            var n = new Nodo
            {
                Id = i + bas,
                Padre = (int)Math.Min(U32(o, p + 4), int.MaxValue),
                Dato = (int)U32(o, p + 8),
                Tipo = o[p + 15],
                Nombre = Texto(o, p + cab, z),
            };
            n.L = Trs(o, p + 0x24);
            n.O = Trs(o, p + 0x54);
            if (n.Padre == n.Id || n.Padre >= T.Count + bas)
                n.Padre = 0;
            res.Add(n);
        }
        // un padre puede venir después de su hijo; solo se corta si hay un círculo
        foreach (var n in res)
        {
            int q = n.Padre;
            int v = 0;
            while (q > 0 && q != n.Id && v++ < res.Count)
                q = res[q - 1].Padre;
            if (q > 0)
                n.Padre = 0;
        }
        foreach (var n in res)
            if (n.Padre > 0)
                res[n.Padre - 1].Hijos.Add(n.Id);
        return res;
    }

    // nodos en orden: primero el padre, luego los hijos
    public static List<Nodo> EnOrden(List<Nodo> N)
    {
        var r = new List<Nodo>();
        var ya = new bool[N.Count + 1];
        void Mete(Nodo n)
        {
            if (ya[n.Id])
                return;
            if (n.Padre > 0)
                Mete(N[n.Padre - 1]);
            if (ya[n.Id])
                return;
            ya[n.Id] = true;
            r.Add(n);
        }
        foreach (var n in N)
            Mete(n);
        return r;
    }

    public static int IndexOf(byte[] o, byte[] pat, int ini)
    {
        for (int i = ini; i <= o.Length - pat.Length; i++)
        {
            int k = 0;
            while (k < pat.Length && o[i + k] == pat[k])
                k++;
            if (k == pat.Length)
                return i;
        }
        return -1;
    }

    static bool Es(byte[] o, int p, string t) =>
        p >= 0 && p + 0x70 <= o.Length && o[p] == t[0] && o[p + 1] == t[1] && o[p + 2] == t[2] && o[p + 3] == t[3];

    static (int[] nodo, M4[] bindInv) TablaPiel(byte[] o, int a)
    {
        int ns = (int)U32(o, a + 0x14);
        if (ns <= 0 || ns > 512 || a + 0x20 + 52 * ns > o.Length)
            return (null, null);
        var t = new int[ns];
        var b = new M4[ns];
        for (int k = 0; k < ns; k++)
        {
            t[k] = (int)U32(o, a + 0x20 + 4 * k);
            int f = a + 0x20 + 4 * ns + 48 * k;
            var m = M4.I();
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                    m[r, c] = F(o, f + 4 * (c * 3 + r));
                m[r, 3] = F(o, f + 36 + 4 * r);
            }
            b[k] = m;
        }
        return (t, b);
    }

    static double Dif(M4 a, M4 b)
    {
        double d = 0;
        for (int k = 0; k < 12; k++)
            d = Math.Max(d, Math.Abs(a.m[k] - b.m[k]));
        return d;
    }

    static double Det(M4 m) =>
        m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1])
        - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0])
        + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);

    // Resumen rápido para el índice
    public static (string nombre, int piel, bool cabeza, int fps, int formas) Resumen(byte[] o)
    {
        var N = Nodos(o);
        var ids = new HashSet<int>();
        int mallas = 0;
        foreach (var n in N)
        {
            if (
                n.Tipo == 1
                && Es(o, n.Dato, "FPS\0")
                && !n.Nombre.StartsWith("SHADOW", StringComparison.OrdinalIgnoreCase)
            )
                mallas++;
            if (n.Tipo == 0x40 && Es(o, n.Dato, "IDOM"))
            {
                var (t, _) = TablaPiel(o, n.Dato);
                if (t != null)
                    foreach (int i in t)
                        ids.Add(i);
            }
        }
        if (N.Count == 0)
            mallas = Modelo.Busca(o, "FPS\0").Count;
        return (
            NombreInterno(N),
            ids.Count,
            N.Any(n => n.Nombre == "Bip01 Head"),
            mallas,
            N.Count(n => n.Tipo == 0x41)
        );
    }

    static string NombreInterno(List<Nodo> N)
    {
        // la malla con piel más importante: "ridomina_body" -> ridomina
        var c = N.Where(n =>
                n.Tipo == 1
                && !n.Nombre.StartsWith("SHADOW", StringComparison.OrdinalIgnoreCase)
                && n.Nombre != "MorphObject"
            )
            .ToList();
        var b =
            c.FirstOrDefault(n =>
                n.Nombre.Contains("body", StringComparison.OrdinalIgnoreCase) || n.Nombre.Contains("dody")
            )
            ?? c.FirstOrDefault(n => n.Hijos.Any(h => N[h - 1].Tipo == 0x40))
            ?? c.FirstOrDefault();
        if (b == null)
            return null;
        string s = b.Nombre;
        foreach (var q in new[] { "_body", "-body", "_dody", "body", "Body" })
            if (s.EndsWith(q) && s.Length > q.Length)
            {
                s = s[..^q.Length];
                break;
            }
        return s;
    }

    // Dónde va una malla con piel: cada hueso "opina" según su pose y gana la opinión más repetida.
    // Así el cuerpo, la cara y el esqueleto siempre quedan en el mismo lugar aunque el archivo los guarde en poses distintas.
    static M4 Alinear(List<Nodo> N, M4 G0, int[] t, M4[] b, Dictionary<int, M4> fijo)
    {
        var ya = new List<M4>();
        var c = new List<(M4 m, string n)>();
        for (int k = 0; k < t.Length; k++)
        {
            if (t[k] < 1 || t[k] > N.Count)
                continue;
            var h = N[t[k] - 1];
            var e = h.Mundo * h.O * b[k];
            if (fijo.ContainsKey(h.Id))
                ya.Add(e);
            c.Add((e, h.Nombre));
        }
        if (c.Count == 0)
            return G0;
        var L = ya.Count > 0 ? ya : c.Select(x => x.m).ToList();
        static bool Cerca(M4 a, M4 b)
        {
            for (int r = 0; r < 3; r++)
            for (int q = 0; q < 4; q++)
                if (Math.Abs(a[r, q] - b[r, q]) > (q == 3 ? 1.5 : 0.03))
                    return false;
            return true;
        }
        int v0 = L.Count(x => Cerca(x, G0));
        int mejor = v0;
        var G = G0;
        foreach (var m in L)
        {
            int v = L.Count(x => Cerca(x, m));
            if (v > mejor)
            {
                mejor = v;
                G = m;
            }
        }
        if (ya.Count == 0 && mejor < 3 && c.Count >= 8)
        {
            int p = c.FindIndex(x => x.n.EndsWith("Pelvis"));
            if (p < 0)
                p = c.FindIndex(x => x.n.Contains("Spine"));
            if (p >= 0)
                G = c[p].m;
        }
        return G;
    }

    // Algunos personajes están guardados acostados o de espaldas: se busca el giro de 90 en 90 que los deja de pie y de frente
    static void Parar(Malla M)
    {
        var N = M.Nodos;
        Vector3? P(string s)
        {
            var n = N.FirstOrDefault(n => n.Nombre == s);
            if (n == null)
                return null;
            var (x, y, z) = n.Mundo.T;
            return new((float)x, (float)y, (float)z);
        }
        var cab = P("Bip01 Head");
        var pi = P("Bip01 L Foot");
        var pd = P("Bip01 R Foot");
        var mi = P("Bip01 L Thigh");
        var md = P("Bip01 R Thigh");
        if (cab == null || pi == null || pd == null || mi == null || md == null)
            return;
        var suelo = (pi.Value + pd.Value) / 2;
        var sube = cab.Value - suelo;
        var lado = mi.Value - md.Value;
        if (sube.Length() < 1 || lado.Length() < 0.01f)
            return;
        sube = Vector3.Normalize(sube);
        lado = Vector3.Normalize(lado);
        double Nota(Func<Vector3, Vector3> f) => -f(sube).Y + 0.9 * f(lado).X * LadoIzq;
        Func<Vector3, Vector3> gana = null;
        double act = Nota(v => v);
        double mejor = act;
        var ejes = new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ };
        M4 R = M4.I();
        for (int a = 0; a < 3; a++)
        for (int sa = -1; sa <= 1; sa += 2)
        for (int bb = 0; bb < 3; bb++)
        for (int sb = -1; sb <= 1; sb += 2)
        {
            if (bb == a)
                continue;
            var x = ejes[a] * sa;
            var y = ejes[bb] * sb;
            var z = Vector3.Cross(x, y);
            Func<Vector3, Vector3> f = v => new(Vector3.Dot(x, v), Vector3.Dot(y, v), Vector3.Dot(z, v));
            double q = Nota(f);
            if (q > mejor + 0.35)
            {
                mejor = q;
                gana = f;
                for (int k = 0; k < 3; k++)
                {
                    var e =
                        k == 0 ? x
                        : k == 1 ? y
                        : z;
                    R[k, 0] = e.X;
                    R[k, 1] = e.Y;
                    R[k, 2] = e.Z;
                }
            }
        }
        if (gana == null)
            return;
        float piso = float.MinValue;
        var cen = gana(suelo);
        foreach (var p in M.Partes)
        {
            for (int k = 0; k < p.V.Count; k++)
            {
                p.V[k] = gana(p.V[k]);
                p.N[k] = gana(p.N[k]);
            }
            if (!p.Arma)
                foreach (var v in p.V)
                    piso = Math.Max(piso, v.Y);
            foreach (var f in p.Formas)
                for (int k = 0; k < f.D.Length; k++)
                {
                    f.D[k] = gana(f.D[k]);
                    f.Dn[k] = gana(f.Dn[k]);
                }
        }
        var mov = new Vector3(-cen.X, -piso, -cen.Z);
        foreach (var p in M.Partes)
            for (int k = 0; k < p.V.Count; k++)
                p.V[k] += mov;
        R[0, 3] = mov.X;
        R[1, 3] = mov.Y;
        R[2, 3] = mov.Z;
        foreach (var n in N)
            n.Mundo = R * n.Mundo;
    }

    const double LadoIzq = -1;

    public static Malla Leer(byte[] o, bool mapa = false)
    {
        var M = new Malla();
        var N = M.Nodos = Nodos(o);
        M.Nombre = NombreInterno(N);
        var tex = Fis.Todas(o);
        var porId = tex.GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.ToList());
        if (N.Count == 0)
        {
            // objeto suelto sin tabla de nodos: cada malla en su lugar
            foreach (int p in Modelo.Busca(o, "FPS\0"))
                if (Es(o, p, "FPS\0"))
                    N.Add(
                        new Nodo
                        {
                            Id = N.Count + 1,
                            Tipo = 1,
                            Dato = p,
                            Nombre = "malla",
                            L = M4.I(),
                            O = M4.I(),
                        }
                    );
        }
        // 1) piel: la pose de reposo real de los huesos sale de las matrices de la malla
        var fijo = new Dictionary<int, M4>();
        var orden = EnOrden(N);
        void Mundos()
        {
            foreach (var n in orden)
                n.Mundo = fijo.TryGetValue(n.Id, out var f) ? f : (n.Padre > 0 ? N[n.Padre - 1].Mundo * n.L : n.L);
        }
        Mundos();
        var pieles = new Dictionary<int, (int[] t, M4[] b)>();
        var marco = new Dictionary<int, M4>();
        foreach (var n in N.Where(n => n.Tipo == 0x40 && n.Padre > 0 && Es(o, n.Dato, "IDOM")))
        {
            var tp = TablaPiel(o, n.Dato);
            if (tp.nodo != null && !pieles.ContainsKey(n.Padre))
                pieles[n.Padre] = tp;
        }
        bool Sombra(Nodo n) => n.Nombre.StartsWith("SHADOW", StringComparison.OrdinalIgnoreCase);
        foreach (var kv in pieles.Where(k => !Sombra(N[k.Key - 1])).OrderByDescending(k => k.Value.t.Length).ToList())
        {
            var mn = N[kv.Key - 1];
            var (t, b) = kv.Value;
            Mundos();
            var G = Alinear(N, mn.Mundo * mn.O, t, b, fijo);
            marco[mn.Id] = G;
            for (int k = 0; k < t.Length; k++)
            {
                if (t[k] < 1 || t[k] > N.Count)
                    continue;
                var h = N[t[k] - 1];
                h.Piel = true;
                if (fijo.ContainsKey(h.Id))
                    continue;
                fijo[h.Id] = G * b[k].Inv() * h.O.Inv();
            }
        }
        if (fijo.Count > 0)
        {
            Mundos();
        }
        // 2) mallas
        foreach (var n in N)
        {
            if (n.Tipo != 1 || !Es(o, n.Dato, "FPS\0"))
                continue;
            bool sombra = Sombra(n);
            if (sombra)
                continue; // sombras proyectadas del juego: no son parte del modelo
            if (mapa && (n.Nombre.StartsWith("shadow", StringComparison.OrdinalIgnoreCase)))
                continue;
            var lotes = Modelo.Lotes(o, n.Dato);
            var ids = Modelo.Materiales(o, n.Dato);
            var usadas = new HashSet<Textura>();
            var G = marco.TryGetValue(n.Id, out var gm) ? gm : n.Mundo * n.O;
            bool volteada = Det(G) < 0;
            pieles.TryGetValue(n.Id, out var piel);
            // hueso al que va pegada si no tiene piel
            int rig = n.Padre;
            while (rig > 0 && N[rig - 1].Tipo != 9)
                rig = N[rig - 1].Padre;
            // formas (caras)
            var formas = new List<(Nodo nodo, Dictionary<(int, int), (Vector3, Vector3)> d)>();
            foreach (int hc in n.Hijos)
            {
                var h = N[hc - 1];
                if (h.Tipo == 0x41 && Es(o, h.Dato, "IDOM"))
                    formas.Add((h, LeerForma(o, h.Dato)));
            }
            M.FormasCara = Math.Max(M.FormasCara, formas.Count);
            var porMat = new Dictionary<(int, int), ParteM>();
            (int, int) mat = (0, 0);
            var elegida = new Dictionary<(int, int), Textura>();
            for (int bi = 0; bi < lotes.Count; bi++)
            {
                var L = lotes[bi];
                if (L.Gif != null)
                {
                    ulong q = BitConverter.ToUInt64(L.Gif, 16 * 7 + 8);
                    int mez = TipoMezcla(L.Gif);
                    int ix = (int)(q & 0xffffffff);
                    int alt = (int)(q >> 32) & 0xff;
                    bool lisa = ((BitConverter.ToUInt64(L.Gif, 80) >> 51) & 1) == 0;
                    mat = (ix, alt << 4 | mez << 1 | (lisa ? 8 : 0)); // lisa: el juego la pinta solo con color, sin textura
                    int psm = (int)((BitConverter.ToUInt64(L.Gif, 32) >> 20) & 63);
                    if (lisa)
                        elegida[mat] = null;
                    else if (!elegida.ContainsKey(mat))
                    {
                        var te = Elegir(ids, ix, alt, psm, porId, tex, usadas);
                        elegida[mat] = te;
                        if (te != null)
                            usadas.Add(te);
                    }
                }
                if (L.Pos == null || L.N == 0 || L.Pos.Length != L.N)
                    continue;
                if (!porMat.TryGetValue(mat, out var P))
                {
                    elegida.TryGetValue(mat, out var tx);
                    bool lisa = (mat.Item2 & 8) != 0;
                    if (tx == null && !lisa && (mat.Item2 & 6) != 0 && Modelo.Reflejo(o, n.Dato))
                        continue;
                    if (tx == null && !lisa && (ids.orden.Count > 0 || ids.fis.Count > 0))
                        M.Avisos.Add($"{n.Nombre}: falta la textura del material {mat.Item1}");
                    P = new ParteM
                    {
                        Nombre = n.Nombre.Length > 0 ? n.Nombre : "malla",
                        Nodo = n.Id,
                        Tex = tx,
                        Sombra = sombra,
                        Mezcla = (mat.Item2 >> 1) & 3,
                        SinTextura = lisa,
                    };
                    porMat[mat] = P;
                    P.Arma = rig > 0 && N[rig - 1].Nombre.StartsWith("Weapon");
                    foreach (var f in formas)
                        P.Formas.Add(new Forma());
                    M.Partes.Add(P);
                    if (tx != null && !M.Texturas.Contains(tx))
                        M.Texturas.Add(tx);
                }
                int o0 = P.V.Count;
                for (int k = 0; k < L.N; k++)
                {
                    var (x, y, z) = G.P(L.Pos[k].X, L.Pos[k].Y, L.Pos[k].Z);
                    P.V.Add(new((float)x, (float)y, (float)z));
                    var (a, b, c) = G.D(L.Nrm[k].X, L.Nrm[k].Y, L.Nrm[k].Z);
                    var nn = new Vector3((float)a, (float)b, (float)c);
                    P.N.Add(nn.Length() > 1e-6f ? Vector3.Normalize(nn) : -Vector3.UnitY);
                    P.Uv.Add(L.Uv != null && k < L.Uv.Length ? L.Uv[k] : Vector2.Zero);
                    P.Col.Add(L.Col != null && k < L.Col.Length ? L.Col[k] : 0x80808080);
                    var pw = new List<(int, float)>();
                    if (piel.t != null && L.Pesos != null)
                        foreach (var (s, w) in L.Pesos[k])
                        {
                            if (s >= 0 && s < piel.t.Length)
                                pw.Add((piel.t[s], w));
                            else
                                M.Avisos.Add("peso fuera de tabla");
                        }
                    if (pw.Count == 0)
                        pw.Add((rig, 1f));
                    P.W.Add(pw);
                }
                for (int fi = 0; fi < formas.Count; fi++)
                {
                    var fo = P.Formas[fi];
                    fo.D ??= Array.Empty<Vector3>();
                    fo.Dn ??= Array.Empty<Vector3>();
                    var D = new Vector3[o0 + L.N];
                    var Dn = new Vector3[o0 + L.N];
                    fo.D.CopyTo(D, 0);
                    fo.Dn.CopyTo(Dn, 0);
                    for (int k = 0; k < L.N; k++)
                        if (formas[fi].d.TryGetValue((bi, k), out var dd))
                        {
                            var (x, y, z) = G.D(dd.Item1.X, dd.Item1.Y, dd.Item1.Z);
                            D[o0 + k] = new((float)x, (float)y, (float)z);
                            (x, y, z) = G.D(dd.Item2.X, dd.Item2.Y, dd.Item2.Z);
                            Dn[o0 + k] = new((float)x, (float)y, (float)z);
                        }
                    fo.D = D;
                    fo.Dn = Dn;
                }
                int s0 = 0;
                foreach (int t in L.Tiras)
                {
                    for (int k = 2; k < t; k++)
                    {
                        int a = s0 + k - 2;
                        int b = s0 + k - 1;
                        int c = s0 + k;
                        if (c >= L.N)
                            break;
                        if ((k % 2 == 0) == volteada)
                            (a, b) = (b, a);
                        if (L.Pos[a] == L.Pos[b] || L.Pos[b] == L.Pos[c] || L.Pos[a] == L.Pos[c])
                            continue;
                        P.F.Add(o0 + a);
                        P.F.Add(o0 + b);
                        P.F.Add(o0 + c);
                    }
                    s0 += t;
                }
            }
            NombrarFormas(M.Partes.Where(p => p.Nodo == n.Id).ToList());
        }
        M.Partes.RemoveAll(p => p.F.Count == 0);
        if (
            M.Partes.Count == 0
            && N.Any(n => n.Tipo == 1 && Es(o, n.Dato, "FPS\0"))
            && N.Where(n => n.Tipo == 1 && Es(o, n.Dato, "FPS\0")).All(n => U32(o, n.Dato + 0x44) == 0)
        )
            M.Avisos.Add("El juego guardó este objeto vacío: solo marca dónde salen partículas");
        // capa de destello: la misma malla repetida encima, transparente; fuera del juego las dos se enciman y salen manchas
        if (!mapa)
            for (int i = 1; i < M.Partes.Count; i++)
            {
                var p = M.Partes[i];
                if (p.Mezcla == 0 || p.V.Count == 0)
                    continue;
                string Huella(ParteM z) =>
                    string.Join(
                        "|",
                        z.F.Select(k => z.V[k])
                            .Select(v => (Math.Round(v.X, 1), Math.Round(v.Y, 1), Math.Round(v.Z, 1)))
                            .Distinct()
                            .OrderBy(v => v)
                    );
                if (
                    M
                        .Partes.Take(i)
                        .Any(q => q.F.Count == p.F.Count && q.Nodo == p.Nodo && !q.Copia && Huella(q) == Huella(p))
                )
                    p.Copia = true;
            }
        // segunda copia fija del mismo cuerpo (transformaciones): se deja apagada para que no se encime
        if (!mapa)
            foreach (var p in M.Partes.Where(p => !pieles.ContainsKey(p.Nodo) && N[p.Nodo - 1].Padre == 0))
                if (
                    p.F.Count > 300
                    && M.Partes.Any(q =>
                        q != p && pieles.ContainsKey(q.Nodo) && q.Tex == p.Tex && q.F.Count == p.F.Count
                    )
                )
                    p.Copia = true;
        if (!mapa && (M.FormasCara > 0 || N.Any(n => n.Nombre.StartsWith("Weapon") || n.Nombre.StartsWith("HandBox"))))
            Parar(M);
        return M;
    }

    // registro ALPHA del juego, solo si la malla tiene la mezcla encendida
    static int TipoMezcla(byte[] g)
    {
        if (((BitConverter.ToUInt64(g, 5 * 16) >> 53) & 1) == 0)
            return 0;
        return (g[16] & 0xff) switch
        {
            0x48 => 2,
            0x42 => 3,
            _ => 1,
        };
    }

    static Textura Elegir(
        (Dictionary<int, ulong> porIndice, List<ulong> orden, List<int> fis) m,
        int ix,
        int alt,
        int psm,
        Dictionary<ulong, List<Textura>> porId,
        List<Textura> todas,
        HashSet<Textura> usadas
    )
    {
        Textura Pal(IEnumerable<Textura> L)
        {
            var c = L.Where(t => t.Psm == psm).ToList();
            if (c.Count == 0)
                return null;
            return alt > 0 && alt < c.Count && !c[alt].Vacia ? c[alt] : c[0];
        }
        Textura De(ulong id) => porId.TryGetValue(id, out var L) ? Pal(L.Where(t => t.Fis == L[0].Fis)) : null;
        if (m.porIndice.TryGetValue(ix, out var i0))
        {
            var t = De(i0);
            if (t != null)
                return t;
        }
        var c = m.orden.Select(De).Where(t => t != null).ToList();
        if (c.Count == 0)
        {
            if (ix < m.fis.Count)
            {
                var t = Pal(todas.Where(t => t.Fis == m.fis[ix]));
                if (t != null)
                    return t;
            }
            c = m.fis.Select(f => Pal(todas.Where(t => t.Fis == f))).Where(t => t != null).ToList();
        }
        return c.OrderBy(t => t.Vacia).ThenBy(t => usadas.Contains(t)).FirstOrDefault();
    }

    static Dictionary<(int, int), (Vector3, Vector3)> LeerForma(byte[] o, int a)
    {
        var r = new Dictionary<(int, int), (Vector3, Vector3)>();
        int ng = (int)U32(o, a + 0x18);
        int i = a + 0x40;
        int fin = Math.Min(o.Length, a + (int)U32(o, a + 4) + 16);
        for (int g = 0; g < ng && i + 16 <= fin; g++)
        {
            int c = (int)U32(o, i);
            int lote = (int)U32(o, i + 4);
            int tam = (int)U32(o, i + 8);
            if (tam < 16 || i + tam > fin + 16)
                break;
            for (int k = 0; k < c && i + 48 + 32 * k <= o.Length; k++)
            {
                int q = i + 16 + 32 * k;
                r[(lote, (int)U32(o, q + 28))] = (
                    new Vector3(F(o, q), F(o, q + 4), F(o, q + 8)) * 100,
                    new Vector3(F(o, q + 16), F(o, q + 20), F(o, q + 24)) * 100
                );
            }
            i += tam;
        }
        return r;
    }

    static void NombrarFormas(List<ParteM> ps)
    {
        if (ps.Count == 0 || ps[0].Formas.Count == 0)
            return;
        int nf = ps[0].Formas.Count;
        for (int f = 0; f < nf; f++)
            foreach (var p in ps)
                p.Formas[f].Nombre = $"Forma_{f + 1:00}";
    }
}
