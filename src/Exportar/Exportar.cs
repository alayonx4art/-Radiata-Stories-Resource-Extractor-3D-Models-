using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace RadiataTools;

// Exportadores propios: PNG, OBJ (Y arriba), Collada (Z arriba, piel y huesos), GLB (piel, huesos y formas de cara) y ZIP
static class Exportar
{
    static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    static string F(double v) => (Math.Abs(v) < 1e-7 ? 0 : v).ToString("0.######", CI);

    public static string Limpio(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s ?? "")
            sb.Append((c < 128 && char.IsLetterOrDigit(c)) || c == '_' || c == '-' ? c : '_');
        return sb.Length > 0 ? sb.ToString() : "modelo";
    }

    static Dictionary<Textura, string> Texturas(Escena e, string carpeta, string baseNom)
    {
        var r = new Dictionary<Textura, string>();
        int k = 0;
        foreach (var t in e.Texturas)
        {
            string n = $"{baseNom}_tex{k++}.png";
            Png.Guardar(t.Rgba, t.W, t.H, Path.Combine(carpeta, n));
            r[t] = n;
        }
        return r;
    }

    public static void Pngs(Escena e, string carpeta) => Texturas(e, carpeta, Limpio(e.Nombre));

    // .zip con el .dae y sus texturas (y el .glb si tiene cara animable)
    public static void Zip(Escena e, string ruta)
    {
        string tmp = Path.Combine(Path.GetTempPath(), "RadiataTools_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        try
        {
            string b = Limpio(Path.GetFileNameWithoutExtension(ruta));
            Dae(e, Path.Combine(tmp, b + ".dae"));
            if (File.Exists(ruta))
                File.Delete(ruta);
            ZipFile.CreateFromDirectory(tmp, ruta, CompressionLevel.Optimal, false);
        }
        finally
        {
            try
            {
                Directory.Delete(tmp, true);
            }
            catch { }
        }
    }

    static float Alfa(Pieza3D p)
    {
        if (p.Mezcla == 0 || p.Col == null || p.Col.Length == 0)
            return 1;
        double s = 0;
        foreach (var c in p.Col)
            s += (c >> 24) & 255;
        return (float)Math.Min(1, s / p.Col.Length / 126.0);
    } // sin mezcla la pieza es sólida, diga lo que diga el color

    public static bool Translucida(Pieza3D p) => p.Mezcla >= 2 || Alfa(p) < 0.75f;

    public static float AlfaMedia(Pieza3D p) => Alfa(p);

    public static void Obj(Escena e, string ruta)
    {
        string dir = Path.GetDirectoryName(ruta);
        string b = Path.GetFileNameWithoutExtension(ruta);
        string bt = Limpio(b);
        var tx = Texturas(e, dir, bt);
        using var o = new StreamWriter(ruta, false, new UTF8Encoding(false));
        o.Write($"# Radiata Tools - alayonx4\nmtllib {b}.mtl\n");
        int bas = 1;
        int i = 0;
        foreach (var p in e.Piezas)
        {
            string mn = p.Tex != null ? Path.GetFileNameWithoutExtension(tx[p.Tex]) : "sin_textura";
            o.Write($"o {Limpio(p.Nombre)}_{i++}\n");
            for (int k = 0; k < p.P.Length; k += 3)
                o.Write($"v {F(p.P[k])} {F(p.P[k + 1])} {F(p.P[k + 2])}\n");
            for (int k = 0; k < p.Uv.Length; k += 2)
                o.Write($"vt {F(p.Uv[k])} {F(1 - p.Uv[k + 1])}\n");
            for (int k = 0; k < p.N.Length; k += 3)
                o.Write($"vn {F(p.N[k])} {F(p.N[k + 1])} {F(p.N[k + 2])}\n");
            o.Write($"usemtl {mn}\n");
            for (int k = 0; k < p.T.Length; k += 3)
            {
                int a = p.T[k] + bas;
                int c = p.T[k + 1] + bas;
                int d = p.T[k + 2] + bas;
                o.Write($"f {a}/{a}/{a} {c}/{c}/{c} {d}/{d}/{d}\n");
            }
            bas += p.P.Length / 3;
        }
        var m = new StringBuilder();
        foreach (var kv in tx)
            m.Append($"newmtl {Path.GetFileNameWithoutExtension(kv.Value)}\nKd 1 1 1\nmap_Kd {kv.Value}\n\n");
        m.Append("newmtl sin_textura\nKd 0.7 0.7 0.7\n");
        File.WriteAllText(Path.Combine(dir, b + ".mtl"), m.ToString());
    }

    // piezas del mismo nodo -> un objeto
    static List<(string nom, List<Pieza3D> ps)> Grupos(Escena e)
    {
        var L = new List<(string, List<Pieza3D>)>();
        var usados = new HashSet<string>();
        foreach (var p in e.Piezas)
        {
            if (
                L.Count > 0
                && L[^1].Item2[0].Nombre == p.Nombre
                && L[^1].Item2[0].DP.Count == p.DP.Count
                && L[^1].Item2[0].Tex != p.Tex
            )
            {
                L[^1].Item2.Add(p);
                continue;
            }
            string n = p.Nombre == "MorphObject" ? "cara" : Limpio(p.Nombre);
            string n2 = n;
            int k = 2;
            while (!usados.Add(n2))
                n2 = n + "_" + k++;
            L.Add((n2, new() { p }));
        }
        return L;
    }

    // vista (Y arriba) -> Collada Z arriba: (X,-Z,Y)
    static M4 B()
    {
        var b = M4.I();
        b[1, 1] = 0;
        b[1, 2] = -1;
        b[2, 1] = 1;
        b[2, 2] = 0;
        return b;
    }

    static string Mat(M4 m)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < 4; r++)
        for (int c = 0; c < 4; c++)
        {
            if (sb.Length > 0)
                sb.Append(' ');
            sb.Append(F(m[r, c]));
        }
        return sb.ToString();
    }

    public static void Dae(Escena e, string ruta)
    {
        string dir = Path.GetDirectoryName(ruta);
        string b = Limpio(Path.GetFileNameWithoutExtension(ruta));
        var tx = Texturas(e, dir, b);
        var Bm = B();
        var Bi = Bm.Inv();
        string nom = Limpio(e.Nombre ?? b);
        var x = new StringBuilder();
        var usa = e.Piezas.Any(p => p.Tex == null);
        x.Append(
            "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<COLLADA xmlns=\"http://www.collada.org/2005/11/COLLADASchema\" version=\"1.4.1\">\n<asset><contributor><author>alayonx4</author><authoring_tool>Radiata Tools</authoring_tool></contributor><unit name=\"meter\" meter=\"1\"/><up_axis>Z_UP</up_axis></asset>\n<library_images>"
        );
        var mats = tx.ToDictionary(k => k.Key, k => Path.GetFileNameWithoutExtension(k.Value));
        foreach (var kv in tx)
            x.Append(
                $"<image id=\"{mats[kv.Key]}-img\" name=\"{mats[kv.Key]}\"><init_from>{kv.Value}</init_from></image>"
            );
        x.Append("</library_images>\n<library_effects>");
        var conAlfa = mats.Where(k =>
            {
                for (int q = 3; q < k.Key.Rgba.Length; q += 4)
                    if (k.Key.Rgba[q] < 200)
                        return true;
                return false;
            })
            .Select(k => k.Value)
            .ToHashSet();
        foreach (var n in mats.Values)
            x.Append(
                $"<effect id=\"{n}-fx\"><profile_COMMON><newparam sid=\"{n}-surf\"><surface type=\"2D\"><init_from>{n}-img</init_from></surface></newparam><newparam sid=\"{n}-samp\"><sampler2D><source>{n}-surf</source><minfilter>NEAREST</minfilter><magfilter>NEAREST</magfilter></sampler2D></newparam><technique sid=\"common\"><lambert><diffuse><texture texture=\"{n}-samp\" texcoord=\"UVMap\"/></diffuse>{(conAlfa.Contains(n) ? $"<transparent opaque=\"A_ONE\"><texture texture=\"{n}-samp\" texcoord=\"UVMap\"/></transparent><transparency><float>1</float></transparency>" : "")}</lambert></technique></profile_COMMON></effect>"
            );
        if (usa)
            x.Append(
                "<effect id=\"sin_textura-fx\"><profile_COMMON><technique sid=\"common\"><lambert><diffuse><color>0.7 0.7 0.7 1</color></diffuse></lambert></technique></profile_COMMON></effect>"
            );
        x.Append("</library_effects>\n<library_materials>");
        foreach (var n in mats.Values.Concat(usa ? new[] { "sin_textura" } : Array.Empty<string>()))
            x.Append($"<material id=\"{n}-mat\" name=\"{n}\"><instance_effect url=\"#{n}-fx\"/></material>");
        x.Append("</library_materials>\n");
        var G = Grupos(e);
        var W = e.Huesos.Select(h => Bm * h.Mundo * Bi).ToList();
        var ids = new List<string>();
        var us = new HashSet<string>(G.Select(g => "obj_" + g.nom));
        foreach (var h in e.Huesos)
        {
            string s = Limpio(h.Nombre);
            string s2 = s;
            int k = 2;
            while (!us.Add(s2))
                s2 = s + "_" + k++;
            ids.Add(s2);
        }
        bool piel = e.Huesos.Count > 0;
        string nx =
            "<param name=\"X\" type=\"float\"/><param name=\"Y\" type=\"float\"/><param name=\"Z\" type=\"float\"/>";
        var geo = new StringBuilder();
        var con = new StringBuilder();
        var esc = new StringBuilder();
        void Fuente(StringBuilder s, string id, List<double> d, int st, string pars)
        {
            s.Append($"<source id=\"{id}\"><float_array id=\"{id}-a\" count=\"{d.Count}\">");
            for (int k = 0; k < d.Count; k++)
            {
                if (k > 0)
                    s.Append(' ');
                s.Append(F(d[k]));
            }
            s.Append(
                $"</float_array><technique_common><accessor source=\"#{id}-a\" count=\"{d.Count / st}\" stride=\"{st}\">{pars}</accessor></technique_common></source>\n"
            );
        }
        var hijos = new Dictionary<int, List<int>>();
        for (int k = 0; k < W.Count; k++)
        {
            int pa = e.Huesos[k].Padre;
            if (!hijos.ContainsKey(pa))
                hijos[pa] = new();
            hijos[pa].Add(k);
        }
        foreach (var (gn, ps) in G)
        {
            string g = "obj_" + gn;
            var P = new List<double>();
            var N = new List<double>();
            var U = new List<double>();
            var tr = new List<(string m, int[] t, int o)>();
            var hh = new List<int[]>();
            var ww = new List<float[]>();
            var loc = new Dictionary<int, int>();
            var P3 = new List<int>();
            foreach (var p in ps)
            {
                int o0 = P3.Count;
                for (int k = 0; k < p.P.Length; k += 3)
                {
                    if (!loc.TryGetValue(p.Pos[k / 3], out int v))
                    {
                        loc[p.Pos[k / 3]] = v = loc.Count;
                        P.Add(p.P[k]);
                        P.Add(-p.P[k + 2]);
                        P.Add(p.P[k + 1]);
                        hh.Add(p.H[k / 3]);
                        ww.Add(p.W[k / 3]);
                    }
                    P3.Add(v);
                    N.Add(p.N[k]);
                    N.Add(-p.N[k + 2]);
                    N.Add(p.N[k + 1]);
                }
                for (int k = 0; k < p.Uv.Length; k += 2)
                {
                    U.Add(p.Uv[k]);
                    U.Add(1 - p.Uv[k + 1]);
                }
                tr.Add((p.Tex != null ? mats[p.Tex] : "sin_textura", p.T, o0));
            }
            geo.Append($"<geometry id=\"{g}-mesh\" name=\"{gn}\"><mesh>\n");
            Fuente(geo, g + "-pos", P, 3, nx);
            Fuente(geo, g + "-nrm", N, 3, nx);
            Fuente(geo, g + "-uv", U, 2, "<param name=\"S\" type=\"float\"/><param name=\"T\" type=\"float\"/>");
            geo.Append($"<vertices id=\"{g}-vtx\"><input semantic=\"POSITION\" source=\"#{g}-pos\"/></vertices>\n");
            foreach (var (m, t, o0) in tr)
            {
                geo.Append(
                    $"<triangles material=\"{m}-mat\" count=\"{t.Length / 3}\"><input semantic=\"VERTEX\" source=\"#{g}-vtx\" offset=\"0\"/><input semantic=\"NORMAL\" source=\"#{g}-nrm\" offset=\"1\"/><input semantic=\"TEXCOORD\" source=\"#{g}-uv\" offset=\"1\" set=\"0\"/><p>"
                );
                for (int k = 0; k < t.Length; k++)
                {
                    if (k > 0)
                        geo.Append(' ');
                    geo.Append(P3[t[k] + o0]).Append(' ').Append(t[k] + o0);
                }
                geo.Append("</p></triangles>\n");
            }
            geo.Append("</mesh></geometry>\n");
            string bind =
                "<bind_material><technique_common>"
                + string.Concat(
                    tr.Select(t => t.m)
                        .Distinct()
                        .Select(n =>
                            $"<instance_material symbol=\"{n}-mat\" target=\"#{n}-mat\"><bind_vertex_input semantic=\"UVMap\" input_semantic=\"TEXCOORD\" input_set=\"0\"/></instance_material>"
                        )
                )
                + "</technique_common></bind_material>";
            if (piel)
            {
                con.Append(
                    $"<controller id=\"{g}-skin\" name=\"Esqueleto\"><skin source=\"#{g}-mesh\"><bind_shape_matrix>1 0 0 0 0 1 0 0 0 0 1 0 0 0 0 1</bind_shape_matrix>\n<source id=\"{g}-j\"><Name_array id=\"{g}-j-a\" count=\"{W.Count}\">{string.Join(" ", ids)}</Name_array><technique_common><accessor source=\"#{g}-j-a\" count=\"{W.Count}\" stride=\"1\"><param name=\"JOINT\" type=\"name\"/></accessor></technique_common></source>\n"
                );
                con.Append(
                    $"<source id=\"{g}-ib\"><float_array id=\"{g}-ib-a\" count=\"{16 * W.Count}\">{string.Join(" ", W.Select(m => Mat(m.Inv())))}</float_array><technique_common><accessor source=\"#{g}-ib-a\" count=\"{W.Count}\" stride=\"16\"><param name=\"TRANSFORM\" type=\"float4x4\"/></accessor></technique_common></source>\n"
                );
                var wl = new List<double>();
                var vc = new StringBuilder();
                var vv = new StringBuilder();
                for (int k = 0; k < hh.Count; k++)
                {
                    vc.Append(hh[k].Length).Append(' ');
                    for (int q = 0; q < hh[k].Length; q++)
                    {
                        vv.Append(hh[k][q]).Append(' ').Append(wl.Count).Append(' ');
                        wl.Add(ww[k][q]);
                    }
                }
                Fuente(con, g + "-w", wl, 1, "<param name=\"WEIGHT\" type=\"float\"/>");
                con.Append(
                    $"<joints><input semantic=\"JOINT\" source=\"#{g}-j\"/><input semantic=\"INV_BIND_MATRIX\" source=\"#{g}-ib\"/></joints><vertex_weights count=\"{hh.Count}\"><input semantic=\"JOINT\" source=\"#{g}-j\" offset=\"0\"/><input semantic=\"WEIGHT\" source=\"#{g}-w\" offset=\"1\"/><vcount>{vc.ToString().TrimEnd()}</vcount><v>{vv.ToString().TrimEnd()}</v></vertex_weights></skin></controller>\n"
                );
                esc.Append(
                    $"<node id=\"{g}\" name=\"{gn}\" type=\"NODE\"><instance_controller url=\"#{g}-skin\">{string.Concat(hijos.GetValueOrDefault(-1, new()).Select(r => $"<skeleton>#{ids[r]}</skeleton>"))}{bind}</instance_controller></node>\n"
                );
            }
            else
                esc.Append(
                    $"<node id=\"{g}\" name=\"{gn}\" type=\"NODE\"><instance_geometry url=\"#{g}-mesh\">{bind}</instance_geometry></node>\n"
                );
        }
        x.Append("<library_geometries>").Append(geo).Append("</library_geometries>\n");
        if (piel)
            x.Append("<library_controllers>").Append(con).Append("</library_controllers>\n");
        x.Append("<library_visual_scenes><visual_scene id=\"Escena\" name=\"Escena\">\n");
        if (piel)
        {
            void Nodo(int k)
            {
                var loc = e.Huesos[k].Padre >= 0 ? W[e.Huesos[k].Padre].Inv() * W[k] : W[k];
                x.Append(
                    $"<node id=\"{ids[k]}\" name=\"{System.Security.SecurityElement.Escape(e.Huesos[k].Nombre)}\" sid=\"{ids[k]}\" type=\"JOINT\"><matrix sid=\"transform\">{Mat(loc)}</matrix>"
                );
                if (hijos.TryGetValue(k, out var hs))
                    foreach (var c in hs)
                        Nodo(c);
                var ej = W[k];
                float la = e.Huesos[k].Largo;
                x.Append(
                    $"<extra><technique profile=\"blender\"><tip_x sid=\"tip_x\" type=\"float\">{F(ej[0, 1] * la)}</tip_x><tip_y sid=\"tip_y\" type=\"float\">{F(ej[1, 1] * la)}</tip_y><tip_z sid=\"tip_z\" type=\"float\">{F(ej[2, 1] * la)}</tip_z></technique></extra></node>\n"
                );
            }
            x.Append($"<node id=\"{nom}_Esqueleto\" name=\"{nom}_Esqueleto\" type=\"NODE\">");
            foreach (var r in hijos.GetValueOrDefault(-1, new()))
                Nodo(r);
            x.Append("</node>\n");
        }
        x.Append(esc)
            .Append(
                "</visual_scene></library_visual_scenes><scene><instance_visual_scene url=\"#Escena\"/></scene></COLLADA>\n"
            );
        File.WriteAllText(ruta, x.ToString(), new UTF8Encoding(false));
    }

    // ---------- GLB: todo en un archivo, con las formas de la cara como shape keys ----------
    public static void Glb(
        Escena e,
        string ruta,
        IReadOnlyList<Clip> clips = null,
        bool enSitio = false,
        Action<double> prog = null
    )
    {
        var bin = new MemoryStream();
        var bw = new BinaryWriter(bin);
        var vistas = new List<object>();
        var acc = new List<object>();
        int Vista(byte[] d, int destino = 0)
        {
            while (bin.Length % 4 != 0)
                bw.Write((byte)0);
            int o = (int)bin.Length;
            bw.Write(d);
            vistas.Add(
                destino > 0
                    ? new
                    {
                        buffer = 0,
                        byteOffset = o,
                        byteLength = d.Length,
                        target = destino,
                    }
                    : (object)
                        new
                        {
                            buffer = 0,
                            byteOffset = o,
                            byteLength = d.Length,
                        }
            );
            return vistas.Count - 1;
        }
        byte[] FB(float[] f)
        {
            var r = new byte[f.Length * 4];
            Buffer.BlockCopy(f, 0, r, 0, r.Length);
            return r;
        }
        int AF(float[] f, int c, string tipo, bool mm = false, int destino = 34962)
        {
            int v = Vista(FB(f), destino);
            if (mm)
            {
                var mn = new float[c];
                var mx = new float[c];
                Array.Fill(mn, float.MaxValue);
                Array.Fill(mx, float.MinValue);
                for (int k = 0; k < f.Length; k++)
                {
                    mn[k % c] = Math.Min(mn[k % c], f[k]);
                    mx[k % c] = Math.Max(mx[k % c], f[k]);
                }
                acc.Add(
                    new
                    {
                        bufferView = v,
                        componentType = 5126,
                        count = f.Length / c,
                        type = tipo,
                        min = mn,
                        max = mx,
                    }
                );
            }
            else
                acc.Add(
                    new
                    {
                        bufferView = v,
                        componentType = 5126,
                        count = f.Length / c,
                        type = tipo,
                    }
                );
            return acc.Count - 1;
        }
        var imgs = new List<object>();
        var texs = new List<object>();
        var mats = new List<object>();
        var iT = new Dictionary<Textura, int>();
        var iM = new Dictionary<(Textura, bool), int>();
        int k0 = 0;
        foreach (var t in e.Texturas)
        {
            using var ms = new MemoryStream();
            Png.Escribir(ms, t.Rgba, t.W, t.H);
            imgs.Add(
                new
                {
                    bufferView = Vista(ms.ToArray()),
                    mimeType = "image/png",
                    name = $"{Limpio(e.Nombre)}_tex{k0++}",
                }
            );
            texs.Add(new { source = imgs.Count - 1, sampler = 0 });
            iT[t] = texs.Count - 1;
        }
        int Material(Pieza3D p)
        {
            bool tr = Translucida(p);
            if (p.Tex != null && iM.TryGetValue((p.Tex, tr), out int m))
                return m;
            object pbr;
            string n;
            string modo = "OPAQUE";
            if (p.Tex == null)
            {
                n = "sin_textura";
                pbr = new
                {
                    baseColorFactor = new[] { .7f, .7f, .7f, 1f },
                    metallicFactor = 0f,
                    roughnessFactor = 1f,
                };
            }
            else
            {
                n = $"{Limpio(e.Nombre)}_tex{iT[p.Tex]}" + (tr ? "_luz" : "");
                pbr = new
                {
                    baseColorTexture = new { index = iT[p.Tex] },
                    baseColorFactor = new[] { 1f, 1f, 1f, tr ? AlfaMedia(p) : 1f },
                    metallicFactor = 0f,
                    roughnessFactor = 1f,
                };
                bool al = false;
                for (int q = 3; q < p.Tex.Rgba.Length; q += 4)
                    if (p.Tex.Rgba[q] < 200)
                    {
                        al = true;
                        break;
                    }
                if (tr)
                    modo = "BLEND";
                else if (al)
                    modo = "MASK";
            }
            if (p.Mezcla == 2 && p.Tex != null)
                mats.Add(
                    new
                    {
                        name = n.Replace("_luz", "_brillo"),
                        pbrMetallicRoughness = (object)
                            new
                            {
                                baseColorTexture = new { index = iT[p.Tex] },
                                baseColorFactor = new[] { 0f, 0f, 0f, AlfaMedia(p) },
                                metallicFactor = 0f,
                                roughnessFactor = 1f,
                            },
                        emissiveTexture = new { index = iT[p.Tex] },
                        emissiveFactor = new[] { 1f, 1f, 1f },
                        alphaMode = "BLEND",
                        doubleSided = true,
                    }
                ); // en el juego esta pieza suma luz
            else
                mats.Add(
                    modo == "MASK"
                        ? new
                        {
                            name = n,
                            pbrMetallicRoughness = pbr,
                            alphaMode = modo,
                            alphaCutoff = 0.4f,
                            doubleSided = !e.Piezas.Any(q => q.Tex == p.Tex && q.Dobles > 0),
                        }
                        : (object)
                            new
                            {
                                name = n,
                                pbrMetallicRoughness = pbr,
                                alphaMode = modo,
                                doubleSided = !e.Piezas.Any(q => q.Tex == p.Tex && q.Dobles > 0),
                            }
                );
            if (p.Tex != null)
                iM[(p.Tex, tr)] = mats.Count - 1;
            return mats.Count - 1;
        }
        var nodos = new List<object>();
        var mallas = new List<object>();
        var raiz = new List<int>();
        int nh = e.Huesos.Count;
        var hijos = new Dictionary<int, List<int>>();
        for (int k = 0; k < nh; k++)
        {
            int pa = e.Huesos[k].Padre;
            if (!hijos.ContainsKey(pa))
                hijos[pa] = new();
            hijos[pa].Add(k);
        }
        float[] Col(M4 m)
        {
            var r = new float[16];
            for (int c = 0; c < 4; c++)
            for (int f = 0; f < 4; f++)
                r[c * 4 + f] = (float)m[f, c];
            r[3] = r[7] = r[11] = 0;
            r[15] = 1;
            return r;
        }
        for (int k = 0; k < nh; k++)
        {
            var h = e.Huesos[k];
            var loc = h.Padre >= 0 ? e.Huesos[h.Padre].Mundo.Inv() * h.Mundo : h.Mundo;
            var q = Anim.AQuat(loc);
            var (tx, ty, tz) = loc.T;
            var tr = new[] { (float)tx, (float)ty, (float)tz };
            var ro = new[] { q.X, q.Y, q.Z, q.W };
            nodos.Add(
                hijos.TryGetValue(k, out var hs)
                    ? new
                    {
                        name = h.Nombre,
                        translation = tr,
                        rotation = ro,
                        children = hs,
                    }
                    : (object)
                        new
                        {
                            name = h.Nombre,
                            translation = tr,
                            rotation = ro,
                        }
            );
        }
        object pieles = null;
        if (nh > 0)
        {
            nodos.Add(new { name = Limpio(e.Nombre) + "_Esqueleto", children = hijos.GetValueOrDefault(-1, new()) });
            raiz.Add(nh);
            int ib = AF(e.Huesos.SelectMany(h => Col(h.Mundo.Inv())).ToArray(), 16, "MAT4", false, 0);
            pieles = new[]
            {
                new
                {
                    inverseBindMatrices = ib,
                    joints = Enumerable.Range(0, nh).ToArray(),
                    skeleton = nh,
                    name = "Esqueleto",
                },
            };
        }
        foreach (var (gn, ps) in Grupos(e))
        {
            var prim = new List<object>();
            int nf = ps[0].DP.Count;
            foreach (var p in ps)
            {
                int n = p.P.Length / 3;
                var at = new Dictionary<string, int>
                {
                    ["POSITION"] = AF(p.P, 3, "VEC3", true),
                    ["NORMAL"] = AF(p.N, 3, "VEC3"),
                    ["TEXCOORD_0"] = AF(p.Uv, 2, "VEC2"),
                };
                if (e.Mapa && p.Col != null)
                {
                    var c = new float[n * 4];
                    for (int k = 0; k < n; k++)
                    {
                        for (int q = 0; q < 3; q++)
                            c[k * 4 + q] = Math.Min(1f, ((p.Col[k] >> (8 * q)) & 255) / 128f);
                        c[k * 4 + 3] = 1;
                    }
                    at["COLOR_0"] = AF(c, 4, "VEC4");
                }
                if (nh > 0)
                {
                    var j = new byte[n * 4];
                    var w = new float[n * 4];
                    for (int k = 0; k < n; k++)
                    {
                        for (int q = 0; q < p.H[k].Length && q < 4; q++)
                        {
                            j[k * 4 + q] = (byte)p.H[k][q];
                            w[k * 4 + q] = p.W[k][q];
                        }
                        if (p.H[k].Length == 0)
                            w[k * 4] = 1;
                    }
                    if (nh <= 256)
                    {
                        int v = Vista(j, 34962);
                        acc.Add(
                            new
                            {
                                bufferView = v,
                                componentType = 5121,
                                count = n,
                                type = "VEC4",
                            }
                        );
                    }
                    else
                    {
                        var js = new byte[n * 8];
                        for (int k = 0; k < n; k++)
                        for (int q = 0; q < p.H[k].Length && q < 4; q++)
                            BitConverter.TryWriteBytes(js.AsSpan(k * 8 + q * 2), (ushort)p.H[k][q]);
                        int v = Vista(js, 34962);
                        acc.Add(
                            new
                            {
                                bufferView = v,
                                componentType = 5123,
                                count = n,
                                type = "VEC4",
                            }
                        );
                    }
                    at["JOINTS_0"] = acc.Count - 1;
                    at["WEIGHTS_0"] = AF(w, 4, "VEC4");
                }
                var ix = new byte[p.T.Length * 4];
                Buffer.BlockCopy(p.T, 0, ix, 0, ix.Length);
                int vi = Vista(ix, 34963);
                acc.Add(
                    new
                    {
                        bufferView = vi,
                        componentType = 5125,
                        count = p.T.Length,
                        type = "SCALAR",
                    }
                );
                int ii = acc.Count - 1;
                if (nf > 0)
                {
                    var tg = new List<object>();
                    for (int f = 0; f < nf; f++)
                        tg.Add(
                            new Dictionary<string, int>
                            {
                                ["POSITION"] = AF(p.DP[f], 3, "VEC3", true),
                                ["NORMAL"] = AF(p.DN[f], 3, "VEC3"),
                            }
                        );
                    prim.Add(
                        new
                        {
                            attributes = at,
                            indices = ii,
                            material = Material(p),
                            targets = tg,
                        }
                    );
                }
                else
                    prim.Add(
                        new
                        {
                            attributes = at,
                            indices = ii,
                            material = Material(p),
                        }
                    );
            }
            mallas.Add(
                nf > 0
                    ? new
                    {
                        name = gn,
                        primitives = prim,
                        weights = new float[nf],
                        extras = new { targetNames = e.Formas },
                    }
                    : (object)new { name = gn, primitives = prim }
            );
            nodos.Add(
                nh > 0
                    ? new
                    {
                        name = gn,
                        mesh = mallas.Count - 1,
                        skin = 0,
                    }
                    : (object)new { name = gn, mesh = mallas.Count - 1 }
            );
            raiz.Add(nodos.Count - 1);
        }
        var anims = new List<object>();
        var tiempos = new Dictionary<string, int>();
        // Blender abre el archivo en su primera animación: va delante la pose original guardada en el juego, de un solo cuadro
        if (nh > 0 && clips != null && clips.Count > 0)
        {
            var mu = e.Huesos.Select(h => h.Mundo).ToArray();
            var sam = new List<object>();
            var can = new List<object>();
            if (!tiempos.TryGetValue("pose", out int t0))
                tiempos["pose"] = t0 = AF(new float[] { 0 }, 1, "SCALAR", true, 0);
            for (int k = 0; k < nh; k++)
            {
                int pa = e.Huesos[k].Padre;
                var l = pa >= 0 ? mu[pa].Inv() * mu[k] : mu[k];
                var q = Anim.AQuat(l);
                var (x, y, z) = l.T;
                sam.Add(
                    new
                    {
                        input = t0,
                        output = AF(new[] { q.X, q.Y, q.Z, q.W }, 4, "VEC4", false, 0),
                        interpolation = "LINEAR",
                    }
                );
                can.Add(new { sampler = sam.Count - 1, target = new { node = k, path = "rotation" } });
                sam.Add(
                    new
                    {
                        input = t0,
                        output = AF(new[] { (float)x, (float)y, (float)z }, 3, "VEC3", false, 0),
                        interpolation = "LINEAR",
                    }
                );
                can.Add(new { sampler = sam.Count - 1, target = new { node = k, path = "translation" } });
            }
            anims.Add(
                new
                {
                    name = "Pose original",
                    samplers = sam,
                    channels = can,
                }
            );
        }
        // los clips se calculan en paralelo por tandas y se escriben en orden
        if (nh > 0 && clips != null)
            for (int ini = 0; ini < clips.Count; ini += 64)
            {
                int cuantos = Math.Min(64, clips.Count - ini);
                var tanda = new (
                    System.Numerics.Quaternion[][] R,
                    System.Numerics.Vector3[][] T,
                    List<int>[] qr,
                    List<int>[] qt
                )[cuantos];
                System.Threading.Tasks.Parallel.For(
                    0,
                    cuantos,
                    z =>
                    {
                        var c = clips[ini + z];
                        var lec = new Anim.Lector(e, c, enSitio);
                        int nc = (int)Math.Ceiling(c.Total) + 1;
                        var R = new System.Numerics.Quaternion[nh][];
                        var T = new System.Numerics.Vector3[nh][];
                        for (int k = 0; k < nh; k++)
                        {
                            R[k] = new System.Numerics.Quaternion[nc];
                            T[k] = new System.Numerics.Vector3[nc];
                        }
                        for (int f = 0; f < nc; f++)
                        {
                            var D = lec.En(Math.Min(f, c.Total));
                            var W = new M4[nh];
                            for (int k = 0; k < nh; k++)
                                W[k] = Anim.Limpia(D[k] * e.Huesos[k].Mundo);
                            for (int k = 0; k < nh; k++)
                            {
                                int pa = e.Huesos[k].Padre;
                                var l = pa >= 0 ? W[pa].Inv() * W[k] : W[k];
                                var q = Anim.AQuat(l);
                                if (f > 0 && System.Numerics.Quaternion.Dot(q, R[k][f - 1]) < 0)
                                    q = -q;
                                R[k][f] = q;
                                var (x, y, z2) = l.T;
                                T[k][f] = new((float)x, (float)y, (float)z2);
                            }
                        }
                        var a = new List<int>[nh];
                        var b = new List<int>[nh];
                        for (int k = 0; k < nh; k++)
                        {
                            var rk = R[k];
                            var tk = T[k]; // un hueso que no se mueve en todo el clip lleva una sola clave
                            a[k] = rk.All(v => 1 - Math.Abs(System.Numerics.Quaternion.Dot(v, rk[0])) < 4e-7f)
                                ? new() { 0 }
                                : Anim.Reducir(
                                    nc,
                                    (p, q, m) =>
                                        1
                                            - Math.Abs(
                                                System.Numerics.Quaternion.Dot(
                                                    System.Numerics.Quaternion.Slerp(
                                                        rk[p],
                                                        rk[q],
                                                        (m - p) / (float)(q - p)
                                                    ),
                                                    rk[m]
                                                )
                                            )
                                        < 4e-7f
                                );
                            b[k] = tk.All(v => (v - tk[0]).Length() < 2e-4f)
                                ? new() { 0 }
                                : Anim.Reducir(
                                    nc,
                                    (p, q, m) =>
                                        (
                                            System.Numerics.Vector3.Lerp(tk[p], tk[q], (m - p) / (float)(q - p)) - tk[m]
                                        ).Length() < 2e-4f
                                );
                        }
                        tanda[z] = (R, T, a, b);
                    }
                );
                for (int z = 0; z < cuantos; z++)
                {
                    var c = clips[ini + z];
                    var (R, T, QR, QT) = tanda[z];
                    prog?.Invoke((ini + z) / (double)clips.Count);
                    var sam = new List<object>();
                    var can = new List<object>();
                    int Tiempo(List<int> q)
                    {
                        string cl = string.Join(",", q) + "|" + c.Total;
                        if (!tiempos.TryGetValue(cl, out int a))
                            tiempos[cl] = a = AF(
                                q.Select(f => Math.Min(f, c.Total) / Anim.Fps).ToArray(),
                                1,
                                "SCALAR",
                                true,
                                0
                            );
                        return a;
                    }
                    for (int k = 0; k < nh; k++)
                    {
                        var qr = QR[k];
                        int s = AF(
                            qr.SelectMany(f => new[] { R[k][f].X, R[k][f].Y, R[k][f].Z, R[k][f].W }).ToArray(),
                            4,
                            "VEC4",
                            false,
                            0
                        );
                        sam.Add(
                            new
                            {
                                input = Tiempo(qr),
                                output = s,
                                interpolation = "LINEAR",
                            }
                        );
                        can.Add(new { sampler = sam.Count - 1, target = new { node = k, path = "rotation" } });
                        var qt = QT[k];
                        s = AF(
                            qt.SelectMany(f => new[] { T[k][f].X, T[k][f].Y, T[k][f].Z }).ToArray(),
                            3,
                            "VEC3",
                            false,
                            0
                        );
                        sam.Add(
                            new
                            {
                                input = Tiempo(qt),
                                output = s,
                                interpolation = "LINEAR",
                            }
                        );
                        can.Add(new { sampler = sam.Count - 1, target = new { node = k, path = "translation" } });
                    }
                    anims.Add(
                        new
                        {
                            name = Anim.Llano(c.Nombre),
                            samplers = sam,
                            channels = can,
                        }
                    );
                }
            }
        while (bin.Length % 4 != 0)
            bw.Write((byte)0);
        var d = new Dictionary<string, object>
        {
            ["asset"] = new
            {
                version = "2.0",
                generator = "Radiata Tools",
                copyright = "alayonx4",
            },
            ["scene"] = 0,
            ["scenes"] = new[] { new { name = Limpio(e.Nombre), nodes = raiz } },
            ["nodes"] = nodos,
            ["meshes"] = mallas,
            ["accessors"] = acc,
            ["bufferViews"] = vistas,
            ["buffers"] = new[] { new { byteLength = (int)bin.Length } },
        };
        if (mats.Count > 0)
            d["materials"] = mats;
        if (texs.Count > 0)
        {
            d["textures"] = texs;
            d["images"] = imgs;
            d["samplers"] = new[]
            {
                new
                {
                    magFilter = 9728,
                    minFilter = 9728,
                    wrapS = 10497,
                    wrapT = 10497,
                },
            };
        }
        if (pieles != null)
            d["skins"] = pieles;
        if (anims.Count > 0)
            d["animations"] = anims;
        var js2 = JsonSerializer.SerializeToUtf8Bytes(d);
        if (js2.Length % 4 != 0)
        {
            int lj = js2.Length;
            Array.Resize(ref js2, (lj + 3) & ~3);
            for (int k = lj; k < js2.Length; k++)
                js2[k] = 32;
        }
        using var fs = new BinaryWriter(File.Create(ruta));
        int total = 12 + 8 + js2.Length + 8 + (int)bin.Length;
        fs.Write(0x46546C67);
        fs.Write(2);
        fs.Write(total);
        fs.Write(js2.Length);
        fs.Write(0x4E4F534A);
        fs.Write(js2);
        fs.Write((int)bin.Length);
        fs.Write(0x004E4942);
        fs.Flush();
        bin.WriteTo(fs.BaseStream);
    }
}
