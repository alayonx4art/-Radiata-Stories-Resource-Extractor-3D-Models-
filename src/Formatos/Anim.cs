using System.Numerics;
using System.Text;

namespace RadiataTools;

// Animaciones del juego (bloques FAS): por cada hueso, claves de rotación y de posición con su número de cuadro (30 por segundo)
public class Clip
{
    public string Nombre;
    public string Grupo;
    public int Casilla; // posición dentro del paquete Kods
    public byte[] O; // datos del paquete, ya descomprimidos
    public int Pos; // dónde empieza el bloque FAS dentro de O
    public float Dur; // duración en cuadros
    public ulong Huella; // para reconocer clips repetidos
    public List<Pista> Pistas;
    public Clip Luego; // segunda mitad de un ciclo (paso izquierdo y derecho)

    public override string ToString() => $"{Nombre}   ·   {Total / 30:0.0} s";

    public float Total => Dur + (Luego?.Dur ?? 0);
}

// Movimiento de un hueso
public class Pista
{
    public string Nodo;

    // posición: cuadro, valor y tangentes de entrada y salida (curva Hermite)
    public float[] TP;
    public Vector3[] P;
    public Vector3[] En;
    public Vector3[] Sa;

    // rotación: cuadro y cuaternión
    public float[] TR;
    public Quaternion[] R;
}

public static class Anim
{
    public const float Fps = 30;

    static uint U32(byte[] o, int i) => BitConverter.ToUInt32(o, i);

    static int U16(byte[] o, int i) => BitConverter.ToUInt16(o, i);

    static float F(byte[] o, int i) => BitConverter.ToSingle(o, i);

    static Vector3 V(byte[] o, int i) => new(F(o, i), F(o, i + 4), F(o, i + 8));

    static bool Marca(byte[] o, int p, string t)
    {
        if (p < 0 || p + t.Length > o.Length)
            return false;
        for (int k = 0; k < t.Length; k++)
            if (o[p + k] != t[k])
                return false;
        return true;
    }

    static string Nom(byte[] o, int p)
    {
        int z = 0;
        while (z < 16 && o[p + z] != 0)
            z++;
        return Personaje.Texto(o, p, z);
    }

    // un paquete Kods versión 4 es una lista de casillas; cada una apunta a un clip (en unidades de 16 bytes)
    public static List<Clip> Paquete(byte[] o, string grupo)
    {
        var L = new List<Clip>();
        if (!Marca(o, 0, "Kods") || o.Length < 16 || U16(o, 6) != 4)
            return L;
        int n = U16(o, 4);
        int b = (8 + 4 * n + 15) & ~15;
        if (b > o.Length)
            return L;
        for (int k = 0; k < n; k++)
        {
            uint t = U32(o, 8 + 4 * k);
            if (t == 0xffffffff)
                continue;
            long p = b + 16L * t;
            if (p + 48 > o.Length || !Marca(o, (int)p, "FAS\0"))
                continue;
            int tam = (int)U32(o, (int)p + 4);
            if (tam < 32 || p + tam > o.Length + 16)
                continue;
            var c = new Clip
            {
                Grupo = grupo,
                Casilla = k,
                O = o,
                Pos = (int)p,
                Nombre = $"{grupo} {k:000}",
            };
            ulong h = 14695981039346656037;
            int e = (int)Math.Min(o.Length, p + tam);
            for (int q = (int)p; q < e; q++)
            {
                h ^= o[q];
                h *= 1099511628211;
            }
            c.Huella = h;
            try
            {
                Leer(c);
            }
            catch
            {
                continue;
            }
            if (c.Pistas.Count > 0)
                L.Add(c);
        }
        return L;
    }

    static void Leer(Clip c)
    {
        var o = c.O;
        int i = c.Pos + 16;
        int fin = Math.Min(o.Length, c.Pos + 16 + (int)U32(o, c.Pos + 4));
        c.Pistas = new();
        while (i + 32 <= fin)
        {
            int nt = U16(o, i + 20);
            var p = new Pista { Nodo = Nom(o, i) };
            if (nt > 32)
                break;
            i += 32;
            for (int t = 0; t < nt && i + 16 <= fin; t++)
            {
                uint tipo = U32(o, i);
                int modo = U16(o, i + 4);
                int n = U16(o, i + 6);
                int tam = (int)U32(o, i + 8);
                int d = i + 16;
                if (tam < 16 || i + tam > fin)
                    return;
                i += tam;
                if (tipo == 0 && (modo == 0 || modo == 2) && n > 0 && n * 48 <= tam - 16)
                {
                    p.TP = new float[n];
                    p.P = new Vector3[n];
                    p.En = new Vector3[n];
                    p.Sa = new Vector3[n];
                    for (int k = 0; k < n; k++)
                    {
                        int q = d + 48 * k;
                        p.P[k] = V(o, q);
                        p.TP[k] = n == 1 ? 0 : F(o, q + 12);
                        p.En[k] = V(o, q + 16);
                        p.Sa[k] = V(o, q + 32);
                    }
                }
                else if (tipo == 0x01000000 && n > 0)
                {
                    p.TR = new float[n];
                    p.R = new Quaternion[n];
                    if (modo == 0x135)
                        for (int k = 0; k < n; k++) // comprimida: x, y, z en 16 bits y el cuadro; la w se calcula
                        {
                            int q = d + 8 * k;
                            float x = BitConverter.ToInt16(o, q) / 32768f;
                            float y = BitConverter.ToInt16(o, q + 2) / 32768f;
                            float z = BitConverter.ToInt16(o, q + 4) / 32768f;
                            p.R[k] = new(x, y, z, MathF.Sqrt(Math.Max(0, 1 - x * x - y * y - z * z)));
                            p.TR[k] = U16(o, q + 6);
                        }
                    else if ((modo == 3 || modo == 5) && n * 32 <= tam - 16)
                        for (int k = 0; k < n; k++)
                        {
                            int q = d + 32 * k;
                            p.TR[k] = n == 1 ? 0 : F(o, q);
                            var r = new Quaternion(F(o, q + 16), F(o, q + 20), F(o, q + 24), F(o, q + 28));
                            p.R[k] = r.Length() > 1e-6f ? Quaternion.Normalize(r) : Quaternion.Identity;
                        }
                    else
                    {
                        p.TR = null;
                        p.R = null;
                    }
                }
            }
            if (p.TP != null)
                c.Dur = Math.Max(c.Dur, p.TP[^1]);
            if (p.TR != null)
                c.Dur = Math.Max(c.Dur, p.TR[^1]);
            c.Pistas.Add(p);
        }
    }

    public static Vector3 PosEn(Pista p, float t)
    {
        int n = p.TP.Length;
        if (n == 1 || t <= p.TP[0])
            return p.P[0];
        if (t >= p.TP[n - 1])
            return p.P[n - 1];
        int k = 0;
        while (k < n - 2 && t >= p.TP[k + 1])
            k++;
        float d = p.TP[k + 1] - p.TP[k];
        float u = d > 0 ? (t - p.TP[k]) / d : 0;
        float u2 = u * u;
        float u3 = u2 * u;
        return p.P[k] * (2 * u3 - 3 * u2 + 1)
            + p.Sa[k] * (u3 - 2 * u2 + u)
            + p.P[k + 1] * (3 * u2 - 2 * u3)
            + p.En[k + 1] * (u3 - u2);
    }

    public static Quaternion RotEn(Pista p, float t)
    {
        int n = p.TR.Length;
        if (n == 1 || t <= p.TR[0])
            return p.R[0];
        if (t >= p.TR[n - 1])
            return p.R[n - 1];
        int k = 0;
        while (k < n - 2 && t >= p.TR[k + 1])
            k++;
        float d = p.TR[k + 1] - p.TR[k];
        return Quaternion.Slerp(p.R[k], p.R[k + 1], d > 0 ? (t - p.TR[k]) / d : 0);
    }

    static readonly M4 Cs = Vista();
    static readonly M4 Ci = Vista().Inv();

    static M4 Vista()
    {
        var c = M4.I();
        c[0, 0] = -Escena.Escala;
        c[1, 1] = -Escena.Escala;
        c[2, 2] = Escena.Escala;
        return c;
    }

    // Las casillas significan lo mismo en todos los personajes; estos nombres se pusieron viendo qué hace cada una
    static readonly Dictionary<int, string> Basicas = new()
    {
        { 2, "De pie" },
        { 4, "Empieza a caminar" },
        { 6, "Camina, paso 1" },
        { 8, "Camina, paso 2" },
        { 10, "Deja de caminar 1" },
        { 12, "Deja de caminar 2" },
        { 20, "De pie 2" },
        { 64, "Empieza a correr" },
        { 66, "Corre, paso 1" },
        { 68, "Corre, paso 2" },
        { 70, "Deja de correr 1" },
        { 72, "Deja de correr 2" },
        { 184, "Empieza a caminar B" },
        { 186, "Camina B, paso 1" },
        { 188, "Camina B, paso 2" },
        { 244, "Empieza a caminar C" },
        { 246, "Camina C, paso 1" },
        { 248, "Camina C, paso 2" },
    };
    static readonly Dictionary<int, string> Combate = new()
    {
        { 2, "En guardia" },
        { 4, "Empieza a correr" },
        { 6, "Corre, paso 1" },
        { 8, "Corre, paso 2" },
        { 10, "Deja de correr 1" },
        { 12, "Deja de correr 2" },
        { 16, "Se cubre" },
        { 18, "Recibe un golpe" },
        { 20, "Salta hacia atrás" },
        { 32, "Sale volando hacia atrás" },
        { 34, "En el suelo, boca arriba" },
        { 36, "Se levanta, boca arriba" },
        { 102, "Cansado" },
        { 104, "Empieza a correr B" },
        { 106, "Corre B, paso 1" },
        { 108, "Corre B, paso 2" },
        { 110, "Deja de correr B 1" },
        { 112, "Deja de correr B 2" },
        { 132, "Sale volando hacia adelante" },
        { 134, "En el suelo, boca abajo" },
        { 136, "Se levanta, boca abajo" },
        { 204, "Empieza a correr C" },
        { 206, "Corre C, paso 1" },
        { 208, "Corre C, paso 2" },
        { 210, "Deja de correr C 1" },
        { 212, "Deja de correr C 2" },
        { 304, "Empieza a caminar cansado" },
        { 306, "Camina cansado, paso 1" },
        { 308, "Camina cansado, paso 2" },
        { 310, "Deja de caminar cansado 1" },
        { 312, "Deja de caminar cansado 2" },
    };

    // al final de cada paso el juego guarda una cola de más para mezclarlo con el movimiento siguiente; el paso acaba donde acaba el desplazamiento
    static float Corte(Clip c)
    {
        float f = 0;
        foreach (var p in c.Pistas)
            if ((p.Nodo == "MoveBox" || p.Nodo == "Bip01") && p.TP != null)
                f = Math.Max(f, p.TP[^1]);
        return f > 0 ? Math.Min(f, c.Dur) : c.Dur;
    }

    // pone nombre a los grupos y junta los dos pasos de cada caminata en un ciclo completo
    static List<Clip> Nombrar(List<Clip> L, bool persona)
    {
        var r = new List<Clip>();
        int esc = 0;
        int bas = 0;
        int com = 0;
        foreach (var g in L.GroupBy(c => c.Grupo).ToList())
        {
            var h = g.Select(c => c.Casilla).ToHashSet();
            bool cb = h.Contains(32) && h.Contains(34) && h.Contains(36) && h.Contains(2);
            bool ba = !cb && h.Contains(2) && h.Contains(6) && h.Contains(8) && (h.Contains(66) || h.Contains(246));
            int num =
                cb ? ++com
                : ba ? ++bas
                : ++esc;
            string t =
                (
                    cb ? "Combate"
                    : ba ? "Básica"
                    : persona ? "Escena"
                    : "Movimiento"
                ) + (num > 1 || !cb && !ba ? " " + num : "");
            var no =
                cb ? Combate
                : ba ? Basicas
                : null;
            var M = g.ToDictionary(c => c.Casilla);
            foreach (var c in g)
                if (no != null && no.ContainsKey(c.Casilla))
                    c.Dur = Corte(c);
            foreach (var c in g)
            {
                c.Grupo = t;
                c.Nombre =
                    $"{t} {c.Casilla:000}"
                    + (
                        no != null && no.TryGetValue(c.Casilla, out var s)
                            ? " " + (s.EndsWith(", paso 1") && !M.ContainsKey(c.Casilla + 2) ? s[..^8] : s)
                            : ""
                    );
                if (
                    no != null
                    && no.TryGetValue(c.Casilla, out var s1)
                    && s1.EndsWith(", paso 1")
                    && M.TryGetValue(c.Casilla + 2, out var c2)
                )
                    r.Add(
                        new Clip
                        {
                            Grupo = t,
                            Casilla = c.Casilla,
                            O = c.O,
                            Pos = c.Pos,
                            Dur = c.Dur,
                            Pistas = c.Pistas,
                            Huella = c.Huella,
                            Luego = c2,
                            Nombre = $"{t} {c.Casilla:000} {s1[..^8]} (ciclo)",
                        }
                    );
                r.Add(c);
            }
        }
        return r;
    }

    // cuántas pistas mueven huesos que este modelo sí tiene
    public static double Coincide(Clip c, HashSet<string> nodos)
    {
        int t = 0;
        int s = 0;
        foreach (var p in c.Pistas)
            if (p.Nodo.StartsWith("Bip01"))
            {
                t++;
                if (nodos.Contains(p.Nodo))
                    s++;
            }
        if (t == 0)
            foreach (var p in c.Pistas)
            {
                t++;
                if (nodos.Contains(p.Nodo))
                    s++;
            }
        return t > 0 ? s / (double)t : 0;
    }

    // pista de cada nodo del modelo (mismo nombre; si se repite, en el mismo orden)
    static Pista[] Unir(Escena e, Clip c)
    {
        var r = new Pista[e.Nodos.Count + 1];
        var cola = new Dictionary<string, Queue<Pista>>();
        foreach (var p in c.Pistas)
        {
            if (!cola.TryGetValue(p.Nodo, out var q))
                cola[p.Nodo] = q = new();
            q.Enqueue(p);
        }
        foreach (var n in e.Nodos)
            if (n.Nombre.Length > 0 && cola.TryGetValue(n.Nombre, out var q) && q.Count > 0)
                r[n.Id] = q.Count > 1 ? q.Dequeue() : q.Peek();
        return r;
    }

    public class Lector
    {
        readonly Escena e;
        readonly Pista[] pi;
        readonly List<Nodo> orden;
        readonly M4[] mundo;
        readonly M4[] inv;
        readonly M4[] esc;
        readonly int[] nodoDe;
        readonly Lector sig;
        readonly float dur;
        readonly Vector3 corre;
        public readonly bool EnSitio;
        readonly int caja;

        public Lector(Escena e, Clip c, bool enSitio = false)
        {
            EnSitio = enSitio;
            dur = c.Dur;
            caja = e.Nodos.FirstOrDefault(n => n.Nombre == "MoveBox")?.Id ?? 0;
            var mv = c.Pistas.FirstOrDefault(p => p.Nodo == "MoveBox");
            if (mv?.TP != null)
            {
                corre = mv.P[^1];
                var m2 = c.Luego?.Pistas.FirstOrDefault(p => p.Nodo == "MoveBox");
                if (m2?.TP != null)
                    corre -= m2.P[0];
                corre.Y = 0;
            }
            if (c.Luego != null)
                sig = new Lector(e, c.Luego, enSitio);
            this.e = e;
            pi = Unir(e, c);
            orden = Personaje.EnOrden(e.Nodos);
            mundo = new M4[e.Nodos.Count + 1];
            esc = new M4[e.Nodos.Count + 1];
            nodoDe = e.Huesos.Select(h => h.Nodo).ToArray();
            var g = e.Volteo.Inv();
            inv = e.Huesos.Select(h => h.Nodo > 0 ? e.Nodos[h.Nodo - 1].Mundo.Inv() * Ci * g : M4.I()).ToArray();
            foreach (var n in e.Nodos)
            {
                var s = M4.I();
                for (int k = 0; k < 3; k++)
                    s[k, k] = Math.Sqrt(n.L[0, k] * n.L[0, k] + n.L[1, k] * n.L[1, k] + n.L[2, k] * n.L[2, k]);
                esc[n.Id] = s;
            }
        }

        // cuánto se mueve cada hueso respecto a la pose guardada
        public M4[] En(float t) =>
            sig != null && t >= dur ? sig.En(t - dur, EnSitio ? default : corre) : En(t, default);

        M4[] En(float t, Vector3 mas)
        {
            foreach (var n in orden)
            {
                var p = pi[n.Id];
                var L = n.L;
                if (p != null && (p.TP != null || p.TR != null))
                {
                    M4 m;
                    if (p.TR != null)
                    {
                        var q = RotEn(p, t);
                        m = M4.Quat(-q.X, -q.Y, -q.Z, q.W, 0, 0, 0) * esc[n.Id];
                    }
                    else
                    {
                        m = n.L.Copia();
                    }
                    if (p.TP != null)
                    {
                        var v = PosEn(p, t);
                        if (n.Id == caja)
                        {
                            if (EnSitio)
                            {
                                v.X = 0;
                                v.Z = 0;
                            }
                            v += mas;
                        }
                        m[0, 3] = v.X;
                        m[1, 3] = v.Y;
                        m[2, 3] = v.Z;
                    }
                    else
                    {
                        m[0, 3] = n.L[0, 3];
                        m[1, 3] = n.L[1, 3];
                        m[2, 3] = n.L[2, 3];
                    }
                    L = m;
                }
                mundo[n.Id] = n.Padre > 0 ? mundo[n.Padre] * L : L;
            }
            var r = new M4[nodoDe.Length];
            for (int k = 0; k < r.Length; k++)
                r[k] = nodoDe[k] > 0 ? Cs * mundo[nodoDe[k]] * inv[k] : M4.I();
            return r;
        }
    }

    // malla deformada
    public static (float[] P, float[] N) Deformar(Pieza3D p, M4[] D, float[] pesosCara = null)
    {
        float[] P = p.P;
        float[] N = p.N;
        if (pesosCara != null && p.DP.Count > 0 && pesosCara.Any(w => w != 0))
        {
            P = (float[])P.Clone();
            N = (float[])N.Clone();
            for (int f = 0; f < p.DP.Count && f < pesosCara.Length; f++)
            {
                float w = pesosCara[f];
                if (w == 0)
                    continue;
                for (int i = 0; i < P.Length; i++)
                {
                    P[i] += p.DP[f][i] * w;
                    N[i] += p.DN[f][i] * w;
                }
            }
        }
        int n = P.Length / 3;
        var q = new float[P.Length];
        var u = new float[P.Length];
        var M = new float[D.Length][];
        for (int k = 0; k < D.Length; k++)
        {
            M[k] = new float[12];
            for (int i = 0; i < 12; i++)
                M[k][i] = (float)D[k].m[i];
        }
        for (int k = 0; k < n; k++)
        {
            var h = p.H[k];
            var w = p.W[k];
            int j = k * 3;
            float x = P[j];
            float y = P[j + 1];
            float z = P[j + 2];
            float a = N[j];
            float b = N[j + 1];
            float c = N[j + 2];
            if (h.Length == 0)
            {
                q[j] = x;
                q[j + 1] = y;
                q[j + 2] = z;
                u[j] = a;
                u[j + 1] = b;
                u[j + 2] = c;
                continue;
            }
            float X = 0;
            float Y = 0;
            float Z = 0;
            float A = 0;
            float B = 0;
            float C = 0;
            for (int i = 0; i < h.Length; i++)
            {
                var m = M[h[i]];
                float g = w[i];
                X += g * (m[0] * x + m[1] * y + m[2] * z + m[3]);
                Y += g * (m[4] * x + m[5] * y + m[6] * z + m[7]);
                Z += g * (m[8] * x + m[9] * y + m[10] * z + m[11]);
                A += g * (m[0] * a + m[1] * b + m[2] * c);
                B += g * (m[4] * a + m[5] * b + m[6] * c);
                C += g * (m[8] * a + m[9] * b + m[10] * c);
            }
            float l = MathF.Sqrt(A * A + B * B + C * C);
            if (l < 1e-6f)
                l = 1;
            q[j] = X;
            q[j + 1] = Y;
            q[j + 2] = Z;
            u[j] = A / l;
            u[j + 1] = B / l;
            u[j + 2] = C / l;
        }
        return (q, u);
    }

    // ---------- dónde están las animaciones de cada modelo ----------
    // Van dentro del propio paquete y, en los personajes grandes, en paquetes sueltos justo después (una vez por personaje, para todos sus trajes)
    public static List<Clip> Buscar(Disco d, Entrada e, Escena es, bool sueltas = true, Func<bool> seguir = null)
    {
        var L = new List<Clip>();
        if (es.Mapa || es.Huesos.Count == 0)
            return L;
        var nodos = es.Nodos.Select(n => n.Nombre).Where(s => s.Length > 0).ToHashSet();
        var ya = new HashSet<ulong>();
        var ajenas = new HashSet<ulong>();
        List<Clip> Dentro(byte[] b, int a, int f, bool hastaOtro)
        {
            var r = new List<Clip>();
            var bl = new List<Bloque>();
            Indice.BuscarBloques(b, a, Math.Min(f, b.Length), bl, true);
            bool visto = false;
            int g = 0;
            foreach (var x in bl)
            {
                if (x.Tag == "FPS" || x.Off == a)
                {
                    if (visto && hastaOtro && g > 0)
                        break;
                    visto = true;
                }
                if (x.Tag != "Kods")
                    continue;
                var o = Slz.Descomprimir(b, x.Off);
                if (o != null)
                    r.AddRange(Paquete(o, g++ == 0 ? "Básica" : $"Básica {(char)('A' + g - 1)}"));
            }
            return r;
        }
        void Mete(IEnumerable<Clip> q)
        {
            foreach (var c in q)
                if (!ajenas.Contains(c.Huella) && Coincide(c, nodos) >= 0.6 && ya.Add(c.Huella))
                    L.Add(c);
        }
        var blob = d.Leer(e.Sector, e.Fin);
        Mete(Dentro(blob, e.Ini, e.Fin, true));
        if (e.Id < 0x80000000u || !sueltas)
            return Nombrar(L, e.Clase == "Personaje");
        long s = e.Sector + (e.Fin + 2047) / 2048;
        long tope = Math.Min(d.Sectores, s + 98304);
        int hueco = 0;
        int paq = 0;
        bool sueltos = false;
        while (s < tope && hueco < 96 && (seguir == null || seguir()))
        {
            var c = d.Leer(s, 2048);
            if (c.Length < 2048)
                break;
            if (!Marca(c, 0, "Kods"))
            {
                s++;
                hueco++;
                continue;
            }
            hueco = 0;
            int n = U16(c, 4);
            int ver = U16(c, 6);
            if (ver == 0x2006)
            {
                if (sueltos)
                    break;
                var b = d.Leer(s, 4 << 20);
                int q2 = 2048;
                while (q2 + 4 < b.Length && !Marca(b, q2, "Kods"))
                    q2 += 2048;
                long f = s + q2 / 2048;
                if (q2 < b.Length)
                    Array.Resize(ref b, q2);
                foreach (var x in Dentro(b, 0, b.Length, false))
                    if (!ya.Contains(x.Huella))
                        ajenas.Add(x.Huella);
                s = f;
                continue; // otro traje del mismo personaje
            }
            if (ver != 4)
                break;
            int bas = (8 + 4 * n + 15) & ~15;
            var cab = d.Leer(s, bas);
            long ult = 0;
            for (int k = 0; k < n && 12 + 4 * k <= cab.Length; k++)
            {
                uint t = U32(cab, 8 + 4 * k);
                if (t != 0xffffffff)
                    ult = Math.Max(ult, bas + 16L * t);
            }
            if (ult == 0 || ult > 32 << 20)
                break;
            var fi = d.Leer(s, (int)ult + 16);
            long tam = ult + 16 + (fi.Length >= ult + 8 ? U32(fi, (int)ult + 4) : 0);
            if (tam > 40 << 20)
                break;
            var o = d.Leer(s, (int)tam + 16);
            sueltos = true;
            var cl = Paquete(o, "tmp");
            int antes = L.Count;
            var cb = L.Where(x => x.Grupo == "Básica").Select(x => x.Casilla).ToHashSet();
            if (
                cb.Count > 6
                && cl.Count(x => cb.Contains(x.Casilla)) >= 0.8 * cb.Count
                && cl.Count <= cb.Count + 3
                && cl.Any(x => x.Casilla >= 184)
            )
            {
                s += (tam + 2047) / 2048;
                continue;
            } // las mismas básicas, hechas para otro traje
            string g = "Serie " + paq;
            foreach (var x in cl)
            {
                x.Grupo = g;
                x.Nombre = $"{g} {x.Casilla:000}";
            }
            Mete(cl);
            if (L.Count > antes)
                paq++;
            s += (tam + 2047) / 2048;
        }
        return Nombrar(L, e.Clase == "Personaje");
    }

    // ---------- ayudas para exportar ----------
    public static string Llano(string s)
    {
        s = string.Concat(s.Normalize(NormalizationForm.FormD).Where(ch => ch < 128));
        return s.Replace(",", "").Replace("(", "").Replace(")", "");
    }

    public static M4 Limpia(M4 m)
    {
        var x = new Vector3((float)m[0, 0], (float)m[1, 0], (float)m[2, 0]);
        var y = new Vector3((float)m[0, 1], (float)m[1, 1], (float)m[2, 1]);
        x = Vector3.Normalize(x);
        y = Vector3.Normalize(y - Vector3.Dot(x, y) * x);
        var z = Vector3.Cross(x, y);
        var r = M4.I();
        r[0, 0] = x.X;
        r[1, 0] = x.Y;
        r[2, 0] = x.Z;
        r[0, 1] = y.X;
        r[1, 1] = y.Y;
        r[2, 1] = y.Z;
        r[0, 2] = z.X;
        r[1, 2] = z.Y;
        r[2, 2] = z.Z;
        for (int k = 0; k < 3; k++)
            r[k, 3] = m[k, 3];
        return r;
    }

    public static Quaternion AQuat(M4 m)
    {
        double t = m[0, 0] + m[1, 1] + m[2, 2];
        double x;
        double y;
        double z;
        double w;
        double s;
        if (t > 0)
        {
            s = Math.Sqrt(t + 1) * 2;
            w = s / 4;
            x = (m[2, 1] - m[1, 2]) / s;
            y = (m[0, 2] - m[2, 0]) / s;
            z = (m[1, 0] - m[0, 1]) / s;
        }
        else if (m[0, 0] > m[1, 1] && m[0, 0] > m[2, 2])
        {
            s = Math.Sqrt(1 + m[0, 0] - m[1, 1] - m[2, 2]) * 2;
            w = (m[2, 1] - m[1, 2]) / s;
            x = s / 4;
            y = (m[0, 1] + m[1, 0]) / s;
            z = (m[0, 2] + m[2, 0]) / s;
        }
        else if (m[1, 1] > m[2, 2])
        {
            s = Math.Sqrt(1 + m[1, 1] - m[0, 0] - m[2, 2]) * 2;
            w = (m[0, 2] - m[2, 0]) / s;
            x = (m[0, 1] + m[1, 0]) / s;
            y = s / 4;
            z = (m[1, 2] + m[2, 1]) / s;
        }
        else
        {
            s = Math.Sqrt(1 + m[2, 2] - m[0, 0] - m[1, 1]) * 2;
            w = (m[1, 0] - m[0, 1]) / s;
            x = (m[0, 2] + m[2, 0]) / s;
            y = (m[1, 2] + m[2, 1]) / s;
            z = s / 4;
        }
        return Quaternion.Normalize(new((float)x, (float)y, (float)z, (float)w));
    }

    // deja solo los cuadros necesarios para que el movimiento sea el mismo
    public static List<int> Reducir(int n, Func<int, int, int, bool> cabe)
    {
        var r = new List<int> { 0 };
        int a = 0;
        while (a < n - 1)
        {
            int b = a + 1;
            while (b + 1 < n && b + 1 - a <= 60)
            {
                bool ok = true;
                for (int m = a + 1; m <= b && ok; m++)
                    ok = cabe(a, b + 1, m);
                if (!ok)
                    break;
                b++;
            }
            r.Add(b);
            a = b;
        }
        return r;
    }
}
