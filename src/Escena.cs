using System.Numerics;

namespace RadiataTools;

// Lo que se muestra y exporta, en coordenadas de vista: X derecha, Y arriba, Z hacia el espectador, en metros
public class Pieza3D
{
    public string Nombre;
    public float[] P; // posiciones, tres números por vértice
    public float[] N; // normales
    public float[] Uv;
    public uint[] Col;
    public int[] T; // triángulos
    public Textura Tex;
    public int[][] H; // huesos de cada vértice, hasta 4
    public float[][] W; // y cuánto pesa cada uno
    public List<float[]> DP = new(); // expresiones: diferencia de posición
    public List<float[]> DN = new(); // y de normal
    public int[] Pos; // vértice real (soldado) al que pertenece cada esquina
    public bool Oculta;
    public int Mezcla;
    public int Dobles; // los últimos índices de T que tienen otra cara encimada mirando al revés
}

public class Hueso
{
    public string Nombre;
    public int Padre = -1;
    public int Nodo;
    public M4 Mundo;
    public bool Piel;
    public bool Dibuja;
    public float Largo = 0.05f;
}

public class Escena
{
    public string Nombre;
    public bool Mapa;
    public List<Pieza3D> Piezas = new();
    public List<Hueso> Huesos = new();
    public List<Textura> Texturas = new();
    public List<string> Formas = new();
    public List<string> Avisos = new();
    public List<Nodo> Nodos = new();
    public M4 Volteo = M4.I();
    public List<Clip> Clips = new();

    // capas y faldas: dos caras en el mismo lugar, una por lado. Se marcan para dibujar solo la que mira a la cámara
    // en los mapas hay mallas guardadas con los triángulos al revés: la normal dice cuál es el frente
    void Orientar()
    {
        foreach (var p in Piezas)
        {
            Vector3 G(float[] q, int i) => new(q[i * 3], q[i * 3 + 1], q[i * 3 + 2]);
            double bien = 0;
            double mal = 0;
            for (int k = 0; k + 2 < p.T.Length; k += 3)
            {
                var a = G(p.P, p.T[k]);
                var c = Vector3.Cross(G(p.P, p.T[k + 1]) - a, G(p.P, p.T[k + 2]) - a);
                if (Vector3.Dot(c, G(p.N, p.T[k]) + G(p.N, p.T[k + 1]) + G(p.N, p.T[k + 2])) >= 0)
                    bien += c.Length();
                else
                    mal += c.Length();
            }
            if (mal > bien * 3)
                for (int k = 0; k + 2 < p.T.Length; k += 3)
                    (p.T[k + 1], p.T[k + 2]) = (p.T[k + 2], p.T[k + 1]);
        }
    }

    // El juego guarda la malla en tiras sueltas y repite cada vértice varias veces. Aquí se vuelven a unir:
    // un solo vértice por punto, con la misma normal, los mismos pesos y el mismo movimiento de cara.
    void Soldar()
    {
        bool suave = Huesos.Count(h => h.Piel) > 0;
        // reverso de capas y faldas guardado con la normal del frente: se le da la suya para que no se pegue con la otra cara
        foreach (var p in Piezas)
            if (p.Dobles > 0 && suave)
            {
                var de = new Dictionary<int, int>();
                var ex = new List<int>();
                int n = p.P.Length / 3;
                Vector3 G(float[] q, int i) => new(q[i * 3], q[i * 3 + 1], q[i * 3 + 2]);
                for (int k = p.T.Length - p.Dobles; k + 2 < p.T.Length; k += 3)
                {
                    int i = p.T[k];
                    int j = p.T[k + 1];
                    int l = p.T[k + 2];
                    if (
                        Vector3.Dot(
                            Vector3.Cross(G(p.P, j) - G(p.P, i), G(p.P, l) - G(p.P, i)),
                            G(p.N, i) + G(p.N, j) + G(p.N, l)
                        ) >= 0
                    )
                        continue;
                    for (int c = 0; c < 3; c++)
                    {
                        int v = p.T[k + c];
                        if (!de.TryGetValue(v, out int w))
                        {
                            de[v] = w = n + ex.Count;
                            ex.Add(v);
                        }
                        p.T[k + c] = w;
                    }
                }
                if (ex.Count == 0)
                    continue;
                float[] M(float[] q, int c, float sg = 1) =>
                    q.Concat(ex.SelectMany(v => Enumerable.Range(0, c).Select(u => q[v * c + u] * sg))).ToArray();
                p.P = M(p.P, 3);
                p.N = M(p.N, 3, -1);
                p.Uv = M(p.Uv, 2);
                p.Col = p.Col.Concat(ex.Select(v => p.Col[v])).ToArray();
                p.H = p.H.Concat(ex.Select(v => p.H[v])).ToArray();
                p.W = p.W.Concat(ex.Select(v => p.W[v])).ToArray();
                for (int f = 0; f < p.DP.Count; f++)
                {
                    p.DP[f] = M(p.DP[f], 3);
                    p.DN[f] = M(p.DN[f], 3, -1);
                }
            }
        foreach (var g in Piezas.GroupBy(p => p.Nombre))
        {
            var mapaPos = new Dictionary<(int, int, int), List<int>>();
            var cen = new List<Vector3>();
            var suma = new List<Vector3>();
            var dueno = new List<(Pieza3D p, int k)>();
            var todos = new List<List<(Pieza3D p, int k)>>();
            foreach (var p in g)
            {
                int n = p.P.Length / 3;
                p.Pos = new int[n];
                for (int k = 0; k < n; k++)
                {
                    var q = (
                        (int)Math.Round(p.P[k * 3] * 20000),
                        (int)Math.Round(p.P[k * 3 + 1] * 20000),
                        (int)Math.Round(p.P[k * 3 + 2] * 20000)
                    );
                    var nn = new Vector3(p.N[k * 3], p.N[k * 3 + 1], p.N[k * 3 + 2]);
                    if (!mapaPos.TryGetValue(q, out var L))
                        mapaPos[q] = L = new();
                    int id = -1;
                    float mejor = -0.35f;
                    foreach (int c in L)
                    {
                        float d = Vector3.Dot(Vector3.Normalize(suma[c] + cen[c] * 1e-4f), nn);
                        if (d > mejor)
                        {
                            mejor = d;
                            id = c;
                        }
                    } // la otra cara de una capa se queda aparte
                    if (id < 0)
                    {
                        id = cen.Count;
                        L.Add(id);
                        cen.Add(nn);
                        suma.Add(nn);
                        dueno.Add((p, k));
                        todos.Add(new());
                    }
                    else
                        suma[id] += nn;
                    p.Pos[k] = id;
                    todos[id].Add((p, k));
                }
            }
            for (int id = 0; id < todos.Count; id++)
            {
                var (a, ka) = dueno[id];
                var no = suma[id].Length() > 1e-4f ? Vector3.Normalize(suma[id]) : cen[id];
                for (int f = 0; f < a.DP.Count; f++)
                {
                    // manda la copia que más se mueve, para que la boca no se abra por la costura
                    float mx = -1;
                    int kb = ka;
                    Pieza3D b = a;
                    foreach (var (p, k) in todos[id])
                    {
                        if (f >= p.DP.Count)
                            continue;
                        var d = p.DP[f];
                        float m = d[k * 3] * d[k * 3] + d[k * 3 + 1] * d[k * 3 + 1] + d[k * 3 + 2] * d[k * 3 + 2];
                        if (m > mx)
                        {
                            mx = m;
                            b = p;
                            kb = k;
                        }
                    }
                    foreach (var (p, k) in todos[id])
                        if (f < p.DP.Count)
                            for (int c = 0; c < 3; c++)
                            {
                                p.DP[f][k * 3 + c] = b.DP[f][kb * 3 + c];
                                p.DN[f][k * 3 + c] = b.DN[f][kb * 3 + c];
                            }
                }
                foreach (var (p, k) in todos[id])
                {
                    for (int c = 0; c < 3; c++)
                        p.P[k * 3 + c] = a.P[ka * 3 + c];
                    if (suave)
                    {
                        p.N[k * 3] = no.X;
                        p.N[k * 3 + 1] = no.Y;
                        p.N[k * 3 + 2] = no.Z;
                    }
                    p.H[k] = a.H[ka];
                    p.W[k] = a.W[ka];
                }
            }
        }
        // quitar copias idénticas dentro de cada pieza
        foreach (var p in Piezas)
        {
            int n = p.Pos.Length;
            var nuevo = new int[n];
            var ya = new Dictionary<(int, float, float, uint, float, float, float), int>();
            var q = new List<int>();
            for (int k = 0; k < n; k++)
            {
                var c = (
                    p.Pos[k],
                    p.Uv[k * 2],
                    p.Uv[k * 2 + 1],
                    Mapa ? p.Col[k] : 0u,
                    p.N[k * 3],
                    p.N[k * 3 + 1],
                    p.N[k * 3 + 2]
                );
                if (!ya.TryGetValue(c, out int i))
                {
                    ya[c] = i = q.Count;
                    q.Add(k);
                }
                nuevo[k] = i;
            }
            if (q.Count == n)
                continue;
            float[] E(float[] a, int c)
            {
                var r = new float[q.Count * c];
                for (int i = 0; i < q.Count; i++)
                    Array.Copy(a, q[i] * c, r, i * c, c);
                return r;
            }
            p.P = E(p.P, 3);
            p.N = E(p.N, 3);
            p.Uv = E(p.Uv, 2);
            p.Col = q.Select(i => p.Col[i]).ToArray();
            p.H = q.Select(i => p.H[i]).ToArray();
            p.W = q.Select(i => p.W[i]).ToArray();
            p.Pos = q.Select(i => p.Pos[i]).ToArray();
            for (int f = 0; f < p.DP.Count; f++)
            {
                p.DP[f] = E(p.DP[f], 3);
                p.DN[f] = E(p.DN[f], 3);
            }
            for (int k = 0; k < p.T.Length; k++)
                p.T[k] = nuevo[p.T[k]];
        }
    }

    // Los huesos del juego apuntan según 3ds Max; se giran para que su eje Y vaya hacia el hueso siguiente, como en Blender
    void OrientarHuesos()
    {
        int n = Huesos.Count;
        if (n == 0)
            return;
        var pos = Huesos
            .Select(h =>
            {
                var (x, y, z) = h.Mundo.T;
                return new Vector3((float)x, (float)y, (float)z);
            })
            .ToArray();
        var hij = new List<int>[n];
        var peso = new int[n];
        for (int k = 0; k < n; k++)
            hij[k] = new();
        for (int k = n - 1; k >= 0; k--)
        {
            peso[k]++;
            int p = Huesos[k].Padre;
            if (p >= 0)
            {
                peso[p] += peso[k];
                hij[p].Insert(0, k);
            }
        }
        var dir = new Vector3[n];
        for (int k = 0; k < n; k++)
        {
            string s = Huesos[k].Nombre;
            var c = hij[k].Where(i => (pos[i] - pos[k]).Length() > 0.004f).ToList();
            Vector3 a = default;
            if (c.Count > 0)
            {
                var pr = c.Where(i => Huesos[i].Piel).ToList();
                if (pr.Count == 0)
                    pr = c;
                int Sig(string t) => pr.FindIndex(i => Huesos[i].Nombre.Contains(t));
                int e =
                    s.EndsWith("Neck") ? Sig("Head")
                    : s.EndsWith("Pelvis") || s.Contains("Spine") ? Math.Max(Sig("Spine"), Sig("Neck"))
                    : s.EndsWith("Thigh") ? Sig("Calf")
                    : s.EndsWith("Calf") ? Sig("Foot")
                    : s.EndsWith("UpperArm") ? Sig("Forearm")
                    : s.EndsWith("Forearm") ? Sig("Hand")
                    : -1;
                if (e >= 0)
                    a = pos[pr[e]] - pos[k];
                else if (s.EndsWith("Hand") || s.EndsWith("Head"))
                {
                    if (s.EndsWith("Hand"))
                    {
                        foreach (int i in pr)
                            a += pos[i] - pos[k];
                        a /= pr.Count;
                    }
                }
                else
                    a = pos[pr.OrderByDescending(i => peso[i]).First()] - pos[k];
            }
            int pa = Huesos[k].Padre;
            float l = a.Length();
            if (l < 0.004f)
            {
                if (s.EndsWith("Head"))
                    a = Vector3.UnitY;
                else if (pa >= 0 && dir[pa] != default)
                    a = dir[pa];
                else
                    a = Vector3.UnitY;
                l =
                    s.EndsWith("Head") ? 0.15f
                    : pa >= 0 ? Math.Clamp(Huesos[pa].Largo * 0.6f, 0.02f, 0.12f)
                    : 0.1f;
            }
            Huesos[k].Largo = l;
            dir[k] = Vector3.Normalize(a);
            var y = dir[k];
            var fr = Math.Abs(y.Z) < 0.85f ? Vector3.UnitZ : Vector3.UnitY;
            var z = Vector3.Normalize(fr - Vector3.Dot(fr, y) * y);
            var x = Vector3.Cross(y, z);
            var m = Huesos[k].Mundo;
            for (int f = 0; f < 3; f++)
            {
                m[f, 0] =
                    f == 0 ? x.X
                    : f == 1 ? x.Y
                    : x.Z;
                m[f, 1] =
                    f == 0 ? y.X
                    : f == 1 ? y.Y
                    : y.Z;
                m[f, 2] =
                    f == 0 ? z.X
                    : f == 1 ? z.Y
                    : z.Z;
            }
        }
    }

    // giro a mano de 90 grados: ladeado (eje Z) o de frente (eje Y). También afecta lo que se guarda
    public void Girar(bool ladeado)
    {
        (float, float, float) G(float x, float y, float z) => ladeado ? (y, -x, z) : (z, y, -x);
        void T(float[] a)
        {
            for (int i = 0; i + 2 < a.Length; i += 3)
                (a[i], a[i + 1], a[i + 2]) = G(a[i], a[i + 1], a[i + 2]);
        }
        foreach (var p in Piezas)
        {
            T(p.P);
            T(p.N);
            foreach (var d in p.DP)
                T(d);
            foreach (var d in p.DN)
                T(d);
        }
        float x0 = 1e9f;
        float x1 = -1e9f;
        float y0 = 1e9f;
        foreach (var p in Piezas.Where(p => !p.Oculta))
            for (int i = 0; i < p.P.Length; i += 3)
            {
                x0 = Math.Min(x0, p.P[i]);
                x1 = Math.Max(x1, p.P[i]);
                y0 = Math.Min(y0, p.P[i + 1]);
            }
        float mx = 0;
        float my = 0;
        if (ladeado && x0 < x1)
        {
            mx = -(x0 + x1) / 2;
            my = -y0;
        }
        foreach (var p in Piezas)
            for (int i = 0; i < p.P.Length; i += 3)
            {
                p.P[i] += mx;
                p.P[i + 1] += my;
            }
        var R = M4.I();
        for (int c = 0; c < 3; c++)
        {
            var (a, b, d) = G(c == 0 ? 1 : 0, c == 1 ? 1 : 0, c == 2 ? 1 : 0);
            R[0, c] = a;
            R[1, c] = b;
            R[2, c] = d;
        }
        R[0, 3] = mx;
        R[1, 3] = my;
        foreach (var h in Huesos)
            h.Mundo = R * h.Mundo;
        Volteo = R * Volteo;
    }

    // hacia dónde está abierto un cuarto: el promedio de las paredes mira a la entrada
    public float? Frente()
    {
        double x = 0;
        double z = 0;
        double tot = 0;
        foreach (var p in Piezas.Where(p => !p.Oculta))
            for (int k = 0; k + 2 < p.T.Length; k += 3)
            {
                Vector3 G(int i) => new(p.P[i * 3], p.P[i * 3 + 1], p.P[i * 3 + 2]);
                var c = Vector3.Cross(G(p.T[k + 1]) - G(p.T[k]), G(p.T[k + 2]) - G(p.T[k]));
                float l = c.Length();
                if (l < 1e-9f || Math.Abs(c.Y) > 0.3f * l)
                    continue;
                x += c.X;
                z += c.Z;
                tot += l;
            }
        return tot > 0 && Math.Sqrt(x * x + z * z) > 0.08 * tot ? (float)(Math.Atan2(x, z) * 180 / Math.PI) : null;
    }

    void MarcarDobles()
    {
        static (long, long, long) Q(float[] P, int i) =>
            (
                (long)Math.Round(P[i * 3] * 2000),
                (long)Math.Round(P[i * 3 + 1] * 2000),
                (long)Math.Round(P[i * 3 + 2] * 2000)
            );
        static ((long, long, long), (long, long, long), (long, long, long)) Clave(Pieza3D p, int k, bool rev)
        {
            var a = Q(p.P, p.T[k]);
            var b = Q(p.P, p.T[k + 1]);
            var c = Q(p.P, p.T[k + 2]);
            if (rev)
                (b, c) = (c, b);
            if (b.CompareTo(a) < 0 && b.CompareTo(c) <= 0)
                return (b, c, a);
            if (c.CompareTo(a) < 0 && c.CompareTo(b) <= 0)
                return (c, a, b);
            return (a, b, c);
        }
        var S = new HashSet<((long, long, long), (long, long, long), (long, long, long))>();
        foreach (var p in Piezas)
            for (int k = 0; k + 2 < p.T.Length; k += 3)
                S.Add(Clave(p, k, false));
        foreach (var p in Piezas)
        {
            var A = new List<int>(p.T.Length);
            var B = new List<int>();
            for (int k = 0; k + 2 < p.T.Length; k += 3)
            {
                var D = S.Contains(Clave(p, k, true)) ? B : A;
                D.Add(p.T[k]);
                D.Add(p.T[k + 1]);
                D.Add(p.T[k + 2]);
            }
            p.Dobles = B.Count;
            A.AddRange(B);
            p.T = A.ToArray();
        }
    }

    // copia solo con las piezas visibles, para exportar lo que se ve
    public Escena Visible()
    {
        if (!Piezas.Any(p => p.Oculta))
            return this;
        var ps = Piezas.Where(p => !p.Oculta).ToList();
        return new Escena
        {
            Nombre = Nombre,
            Mapa = Mapa,
            Piezas = ps,
            Huesos = Huesos,
            Nodos = Nodos,
            Volteo = Volteo,
            Clips = Clips,
            Texturas = Texturas.Where(t => ps.Any(p => p.Tex == t)).ToList(),
            Formas = ps.Any(p => p.DP.Count > 0) ? Formas : new(),
        };
    }

    public static bool EsNoche(string n)
    {
        n = n.ToLowerInvariant();
        return EsCielo(n) && (n.Contains("star") || n.Contains("dark") || n.Contains("moon"));
    }

    public static bool EsCielo(string n)
    {
        n = n.ToLowerInvariant();
        return n.StartsWith("wld_")
            && (
                n.Contains("sky")
                || n.Contains("star")
                || n.Contains("cloud")
                || n.Contains("moon")
                || n.Contains("sun0")
            );
    }

    public const float Escala = 0.01f;

    // el juego tiene la Y hacia abajo; se gira media vuelta (giro real, sin espejo) y se pasa a metros
    static readonly M4 C = Giro();

    static M4 Giro()
    {
        var c = M4.I();
        c[0, 0] = -1;
        c[1, 1] = -1;
        c[2, 2] = 1;
        return c;
    }

    static M4 HuesoVista(M4 w)
    {
        // quitar escala y espejo para que el hueso sea una rotación limpia
        var m = C * w;
        var x = new Vector3((float)m[0, 0], (float)m[1, 0], (float)m[2, 0]);
        var y = new Vector3((float)m[0, 1], (float)m[1, 1], (float)m[2, 1]);
        x = x.Length() > 1e-6f ? Vector3.Normalize(x) : Vector3.UnitX;
        y -= Vector3.Dot(x, y) * x;
        y =
            y.Length() > 1e-6f
                ? Vector3.Normalize(y)
                : Vector3.Normalize(Math.Abs(x.Y) < 0.9f ? Vector3.UnitY - x.Y * x : Vector3.UnitZ - x.Z * x);
        var z = Vector3.Cross(x, y);
        var r = M4.I();
        for (int k = 0; k < 3; k++)
        {
            r[k, 0] =
                k == 0 ? x.X
                : k == 1 ? x.Y
                : x.Z;
            r[k, 1] =
                k == 0 ? y.X
                : k == 1 ? y.Y
                : y.Z;
            r[k, 2] =
                k == 0 ? z.X
                : k == 1 ? z.Y
                : z.Z;
            r[k, 3] = m[k, 3] * Escala;
        }
        return r;
    }

    public static Escena DeMalla(Malla M, bool mapa = false)
    {
        var e = new Escena
        {
            Nombre = M.Nombre,
            Mapa = mapa,
            Avisos = M.Avisos,
            Nodos = M.Nodos,
        };
        var N = M.Nodos;
        var idx = new Dictionary<int, int>();
        if (!mapa && N.Count > 0)
        {
            // huesos: descendientes del primer nodo; se dejan fuera cajas de choque y ayudas
            var orden = Personaje.EnOrden(N);
            var mb = N.FirstOrDefault(n => n.Nombre == "MoveBox");
            if (mb == null)
            {
                mb = N.FirstOrDefault(n => n.Nombre == "Bip01") ?? N[0];
                while (mb.Padre > 0)
                    mb = N[mb.Padre - 1];
            }
            var dentro = new HashSet<int> { mb.Id };
            foreach (var n in orden)
                if (dentro.Contains(n.Padre))
                    dentro.Add(n.Id);
            bool Ayuda(string s) =>
                s.StartsWith("FootBox")
                || s.StartsWith("HandBox")
                || s.EndsWith("Footsteps")
                || s.StartsWith("SpCdc")
                || s == "BustupBase"
                || s.StartsWith("SHADOW")
                || s.Length == 0;
            var usa = new HashSet<int>();
            foreach (var p in M.Partes)
            foreach (var w in p.W)
            foreach (var (h, _) in w)
                usa.Add(h);
            foreach (var n in orden)
                if (usa.Contains(n.Id) || (n.Tipo == 9 && dentro.Contains(n.Id) && !Ayuda(n.Nombre)))
                {
                    int pa = n.Padre;
                    while (pa > 0 && !idx.ContainsKey(pa))
                        pa = N[pa - 1].Padre;
                    idx[n.Id] = e.Huesos.Count;
                    string nm = n.Nombre.Length > 0 ? n.Nombre : $"Hueso_{n.Id}";
                    int rep = 2;
                    string b = nm;
                    while (e.Huesos.Any(h => h.Nombre == nm))
                        nm = $"{b}_{rep++}";
                    e.Huesos.Add(
                        new Hueso
                        {
                            Nombre = nm,
                            Padre = pa > 0 ? idx[pa] : -1,
                            Mundo = HuesoVista(n.Mundo),
                            Piel = n.Piel,
                            Nodo = n.Id,
                        }
                    );
                }
            // un objeto rígido sin huesos de verdad no necesita esqueleto
            if (e.Huesos.Count(h => h.Piel) == 0 && e.Huesos.Count <= 2)
            {
                e.Huesos.Clear();
                idx.Clear();
            }
            for (int k = e.Huesos.Count - 1; k >= 0; k--)
            {
                var h = e.Huesos[k];
                if (h.Piel)
                    h.Dibuja = true;
                if (h.Dibuja && h.Padre >= 0)
                    e.Huesos[h.Padre].Dibuja = true;
            }
            foreach (var h in e.Huesos)
                if (
                    !h.Dibuja
                    && h.Padre >= 0
                    && e.Huesos[h.Padre].Piel
                    && (h.Nombre.StartsWith("Dummy") || h.Nombre.StartsWith("Dum"))
                )
                    h.Dibuja = true;
        }
        int nf = M.Partes.Count > 0 ? M.Partes.Max(p => p.Formas.Count) : 0;
        var cara = M.Partes.Where(p => p.Formas.Count > 0).ToList();
        if (nf > 0)
            e.Formas = mapa ? Enumerable.Range(1, nf).Select(k => $"Forma_{k}").ToList() : NombresFormas(cara, nf);
        var luces = new Dictionary<(Textura, int), Textura>();
        // brillos y sombras: el negro no se ve en el juego, así que se convierte en transparencia
        Textura Luz(Textura t, int mz)
        {
            if (t == null || mz < 2)
                return t;
            if (luces.TryGetValue((t, mz), out var r))
                return r;
            var px = (byte[])t.Rgba.Clone();
            for (int i = 0; i < px.Length; i += 4)
            {
                int m = Math.Max(px[i], Math.Max(px[i + 1], px[i + 2]));
                int al = m * px[i + 3] / 255;
                for (int c = 0; c < 3; c++)
                    px[i + c] =
                        mz == 3 ? (byte)0
                        : m > 0 ? (byte)(px[i + c] * 255 / m)
                        : (byte)255;
                px[i + 3] = (byte)al;
            }
            return luces[(t, mz)] = new Textura
            {
                Id = t.Id,
                Fis = t.Fis,
                Psm = t.Psm,
                W = t.W,
                H = t.H,
                Rgba = px,
                Nombre = t.Nombre + (mz == 2 ? "_brillo" : "_sombra"),
            };
        }
        // piezas pintadas solo con color: se guarda una tirita con el degradado entre sus colores, así salen igual en cualquier programa
        void Colorear(ParteM g)
        {
            var c = g.Col.Select(x => new Vector3(x & 255, (x >> 8) & 255, (x >> 16) & 255)).ToList();
            Vector3 a = c[0];
            Vector3 b = c[0];
            float mx = -1;
            var u = c.Distinct().Take(200).ToList();
            foreach (var p in u)
            foreach (var q in u)
            {
                float d = (p - q).LengthSquared();
                if (d > mx)
                {
                    mx = d;
                    a = p;
                    b = q;
                }
            }
            const int W = 64;
            var px = new byte[W * 4 * 4];
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < W; x++)
            {
                var v = Vector3.Lerp(a, b, x / (W - 1f));
                int i = (y * W + x) * 4;
                px[i] = (byte)v.X;
                px[i + 1] = (byte)v.Y;
                px[i + 2] = (byte)v.Z;
                px[i + 3] = 255;
            }
            var e2 = (b - a).LengthSquared();
            g.Tex = new Textura
            {
                W = W,
                H = 4,
                Rgba = px,
                Nombre = "color_" + g.Nombre,
            };
            for (int k = 0; k < c.Count; k++)
            {
                float t = e2 > 0 ? Math.Clamp(Vector3.Dot(c[k] - a, b - a) / e2, 0, 1) : 0;
                g.Uv[k] = new((t * (W - 1) + 0.5f) / W, 0.5f);
                g.Col[k] = (g.Col[k] & 0xff000000u) | 0x808080u;
            }
        }
        foreach (var g in M.Partes)
        {
            if (g.SinTextura && g.V.Count > 0)
                Colorear(g);
            int n = g.V.Count;
            var p = new Pieza3D
            {
                Nombre = g.Nombre,
                Tex = Luz(g.Tex, g.Mezcla),
                Mezcla = g.Mezcla,
                T = g.F.ToArray(),
                P = new float[n * 3],
                N = new float[n * 3],
                Uv = new float[n * 2],
                Col = g.Col.ToArray(),
                H = new int[n][],
                W = new float[n][],
            };
            for (int k = 0; k < n; k++)
            {
                p.P[k * 3] = -g.V[k].X * Escala;
                p.P[k * 3 + 1] = -g.V[k].Y * Escala;
                p.P[k * 3 + 2] = g.V[k].Z * Escala;
                p.N[k * 3] = -g.N[k].X;
                p.N[k * 3 + 1] = -g.N[k].Y;
                p.N[k * 3 + 2] = g.N[k].Z;
                p.Uv[k * 2] = g.Uv[k].X;
                p.Uv[k * 2 + 1] = g.Uv[k].Y;
                var w = g.W[k]
                    .Where(x => idx.ContainsKey(x.nodo))
                    .GroupBy(x => idx[x.nodo])
                    .Select(q => (h: q.Key, w: q.Sum(z => z.w)))
                    .OrderByDescending(x => x.w)
                    .Take(4)
                    .ToList();
                float s = w.Sum(x => x.w);
                if (s <= 0)
                    s = 1;
                p.H[k] = w.Select(x => x.h).ToArray();
                p.W[k] = w.Select(x => x.w / s).ToArray();
            }
            foreach (var f in g.Formas)
            {
                var d = new float[n * 3];
                var dn = new float[n * 3];
                for (int k = 0; k < n && k < f.D.Length; k++)
                {
                    d[k * 3] = -f.D[k].X * Escala;
                    d[k * 3 + 1] = -f.D[k].Y * Escala;
                    d[k * 3 + 2] = f.D[k].Z * Escala;
                    dn[k * 3] = -f.Dn[k].X;
                    dn[k * 3 + 1] = -f.Dn[k].Y;
                    dn[k * 3 + 2] = f.Dn[k].Z;
                }
                p.DP.Add(d);
                p.DN.Add(dn);
            }
            if (mapa && (g.Nombre.Contains("night", StringComparison.OrdinalIgnoreCase) || EsCielo(g.Nombre)))
                p.Oculta = true; // variante nocturna encimada en la de día
            if (g.Copia)
                p.Oculta = true;
            if (!mapa && g.Mezcla >= 2 && e.Huesos.Count(h => h.Piel) >= 12)
                p.Oculta = true; // efectos de ataque: apagados, se prenden en Piezas
            e.Piezas.Add(p);
        }
        if (mapa)
            e.Orientar();
        e.MarcarDobles();
        e.Soldar();
        if (!mapa)
            e.OrientarHuesos();
        foreach (var p in e.Piezas)
            if (p.Tex != null && !e.Texturas.Contains(p.Tex))
                e.Texturas.Add(p.Tex);
        return e;
    }

    public static Escena DeMapa(byte[] rmac, string nombre)
    {
        var e = DeMalla(Personaje.Leer(rmac, true), true);
        e.Nombre = nombre;
        return e;
    }

    // Nombre de cada forma según qué parte de la cara mueve y cuánto
    static List<string> NombresFormas(List<ParteM> ps, int nf)
    {
        // ojos: material de 4 bits; todo lo que se mueve claramente debajo de ellos es la boca
        var ojos = ps.Where(p => p.Tex != null && p.Tex.Psm == 0x14).SelectMany(p => p.V).ToList();
        var todo = ps.SelectMany(p => p.V).ToList();
        float ab = todo.Max(v => v.Y);
        float ar = todo.Min(v => v.Y);
        float alto = ab - ar;
        float yo = ojos.Count > 0 ? ojos.Average(v => v.Y) : ar + alto * 0.55f;
        float corte = yo + (ab - yo) * 0.42f;
        var boca = new float[nf];
        var ojo = new float[nf];
        var baja = new float[nf];
        for (int f = 0; f < nf; f++)
            foreach (var p in ps)
                for (int k = 0; k < p.V.Count && f < p.Formas.Count && k < p.Formas[f].D.Length; k++)
                {
                    float d = p.Formas[f].D[k].Length();
                    if (p.V[k].Y > corte)
                        boca[f] = Math.Max(boca[f], d);
                    else if (Math.Abs(p.V[k].Y - yo) < alto * 0.14f)
                    {
                        ojo[f] = Math.Max(ojo[f], d);
                        baja[f] = Math.Max(baja[f], p.Formas[f].D[k].Y);
                    }
                }
        // el juego ordena siempre igual: primero las bocas para hablar (3 en los principales, 2 en los demás) y luego el parpadeo
        int nb = nf >= 12 ? 3 : Math.Min(2, nf);
        float mo = 0;
        for (int f = nb; f < nf; f++)
            mo = Math.Max(mo, baja[f]);
        int cc = 0;
        int cx = 0;
        var r = new List<string>();
        string[] letra = { "A", "I", "O" };
        for (int f = 0; f < nf; f++)
        {
            if (f < nb)
                r.Add($"Boca_{letra[f]}");
            else if ((nf <= 8 && f == 2) || (nf > 8 && mo > 0 && baja[f] > mo * 0.85f))
            {
                cc++;
                r.Add(cc == 1 ? "Ojos_cerrados" : $"Ojos_cerrados_{cc}");
            }
            else
                r.Add($"Gesto_{++cx}");
        }
        return r;
    }
}
