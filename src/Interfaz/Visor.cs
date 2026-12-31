using System.Runtime.InteropServices;

namespace RadiataTools;

class PiezaD
{
    public int Lista;
    public int ListaDoble;
    public int Tex;
    public bool Alfa;
    public bool Luz;
    public Pieza3D P;
}

class Dibujo
{
    public List<PiezaD> Piezas = new();
    public float[] Min =  { 1e9f, 1e9f, 1e9f };
    public float[] Max =  { -1e9f, -1e9f, -1e9f };
    public List<int> Texs = new();
    public float[] Lineas;
}

class Visor : Control
{
    IntPtr dc;
    IntPtr rc;
    public bool Listo;
    public string Error;
    float? frente;
    float yaw = 20;
    float pitch = 10;
    float dist = 3;
    float[] centro = { 0, 1, 0 };
    Point ult;
    MouseButtons boton;
    public Dibujo Actual;
    public bool VerHuesos = true;
    public bool Culling;
    public bool ColorVert;
    float[] pesos = Array.Empty<float>();
    M4[] pose;
    Escena escena;

    public Visor()
    {
        SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        DoubleBuffered = false;
        BackColor = Color.FromArgb(27, 33, 51);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.Style |= 0x02000000 | 0x04000000;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            dc = GL.GetDC(Handle);
            var p = new GL.PFD
            {
                nSize = (ushort)Marshal.SizeOf<GL.PFD>(),
                nVersion = 1,
                dwFlags = 0x4 | 0x20 | 0x1,
                iPixelType = 0,
                cColorBits = 32,
                cDepthBits = 24,
            };
            int f = GL.ChoosePixelFormat(dc, ref p);
            GL.SetPixelFormat(dc, f, ref p);
            rc = GL.wglCreateContext(dc);
            Listo = rc != IntPtr.Zero && GL.wglMakeCurrent(dc, rc);
            if (!Listo)
                Error = "No se pudo iniciar OpenGL";
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            Listo = false;
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (rc != IntPtr.Zero)
        {
            GL.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
            GL.wglDeleteContext(rc);
        }
        if (dc != IntPtr.Zero)
            GL.ReleaseDC(Handle, dc);
        base.OnHandleDestroyed(e);
    }

    void Activar()
    {
        if (Listo)
            GL.wglMakeCurrent(dc, rc);
    }

    public void Limpiar()
    {
        if (Actual == null || !Listo)
        {
            Actual = null;
            return;
        }
        Activar();
        foreach (var p in Actual.Piezas)
        {
            GL.DeleteLists(p.Lista, 1);
            if (p.ListaDoble != 0)
                GL.DeleteLists(p.ListaDoble, 1);
        }
        ;
        if (Actual.Texs.Count > 0)
            GL.DeleteTextures(Actual.Texs.Count, Actual.Texs.ToArray());
        Actual = null;
    }

    // acercar a la cara (para probar las formas)
    public void VerCara()
    {
        var c = Actual?.Piezas.Where(p => p.P.DP.Count > 0).ToList();
        if (c == null || c.Count == 0)
            return;
        float[] a =  { 1e9f, 1e9f, 1e9f };
        float[] b =  { -1e9f, -1e9f, -1e9f };
        foreach (var p in c)
            for (int i = 0; i < p.P.P.Length; i++)
            {
                a[i % 3] = Math.Min(a[i % 3], p.P.P[i]);
                b[i % 3] = Math.Max(b[i % 3], p.P.P[i]);
            }
        centro = new[] { (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2 };
        dist = Math.Max(0.2f, (b[1] - a[1]) * 2.0f);
        yaw = 12;
        pitch = 2;
        Invalidate();
    }

    public void Encuadrar()
    {
        if (Actual == null)
            return;
        var mn = Actual.Min;
        var mx = Actual.Max;
        if (mn[0] > mx[0])
            return;
        centro = new[] { (mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, (mn[2] + mx[2]) / 2 };
        float r = Math.Max(Math.Max(mx[0] - mn[0], mx[1] - mn[1]), mx[2] - mn[2]);
        dist = Math.Max(0.3f, r * (frente != null ? 1.25f : 1.4f));
        yaw = frente is float fr ? fr + 12 : 20;
        pitch =
            frente != null ? 18
            : r > 20 ? 40
            : 8;
        Invalidate();
    }

    void Compilar(PiezaD d)
    {
        var p = d.P;
        float[] P = p.P;
        float[] N = p.N;
        float am = d.Luz ? Math.Max(0.08f, Exportar.AlfaMedia(p)) : 1;
        if (pose == null && p.DP.Count > 0 && pesos.Any(w => w != 0))
        {
            P = (float[])p.P.Clone();
            N = (float[])p.N.Clone();
            for (int f = 0; f < p.DP.Count && f < pesos.Length; f++)
            {
                float w = pesos[f];
                if (w == 0)
                    continue;
                var dp = p.DP[f];
                var dn = p.DN[f];
                for (int i = 0; i < P.Length; i++)
                {
                    P[i] += dp[i] * w;
                    N[i] += dn[i] * w;
                }
            }
        }
        if (pose != null && p.H.Length > 0 && pose.Length > 0)
            (P, N) = Anim.Deformar(p, pose, pesos);
        for (int parte = 0; parte < 2; parte++)
        {
            int corte = p.T.Length - p.Dobles;
            int ini = parte == 0 ? 0 : corte;
            int fin = parte == 0 ? corte : p.T.Length;
            if (parte == 1 && p.Dobles == 0)
                break;
            GL.NewList(parte == 0 ? d.Lista : d.ListaDoble, GL.COMPILE);
            GL.Begin(GL.TRIANGLES);
            for (int q = ini; q < fin; q++)
            {
                int i = p.T[q];
                float nx = N[i * 3];
                float ny = N[i * 3 + 1];
                float nz = N[i * 3 + 2];
                float luz = ColorVert ? 1f : 0.68f + 0.36f * Math.Max(0, (-nx * 0.3f + ny * 0.6f + nz * 0.7f));
                float r = luz;
                float g = luz;
                float b = luz;
                if (ColorVert && p.Col != null)
                {
                    uint c = p.Col[i];
                    r = (c & 255) / 128f;
                    g = ((c >> 8) & 255) / 128f;
                    b = ((c >> 16) & 255) / 128f;
                }
                if (d.Tex == 0)
                {
                    r *= 0.7f;
                    g *= 0.7f;
                    b *= 0.74f;
                }
                GL.Color4f(Math.Min(1, r), Math.Min(1, g), Math.Min(1, b), am);
                GL.TexCoord2f(p.Uv[i * 2], p.Uv[i * 2 + 1]);
                GL.Vertex3f(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]);
            }
            GL.End();
            GL.EndList();
        }
    }

    // pose de una animación (null = pose guardada en el disco)
    public void Posar(M4[] D)
    {
        if (Actual == null || !Listo || escena == null)
            return;
        pose = D;
        Activar();
        foreach (var d in Actual.Piezas)
            if (!d.P.Oculta)
                Compilar(d);
        Actual.Lineas = Lineas();
        Invalidate();
        Update();
    }

    float[] Lineas()
    {
        var L = new List<float>();
        (double, double, double) T(int k) =>
            pose != null && k < pose.Length ? (pose[k] * escena.Huesos[k].Mundo).T : escena.Huesos[k].Mundo.T;
        for (int k = 0; k < escena.Huesos.Count; k++)
        {
            var h = escena.Huesos[k];
            if (!h.Dibuja || h.Padre < 0)
                continue;
            var (a, b, c) = T(h.Padre);
            var (x, y, z) = T(k);
            L.AddRange(new[] { (float)a, (float)b, (float)c, (float)x, (float)y, (float)z });
        }
        return L.ToArray();
    }

    public void PonerCara(float[] w)
    {
        pesos = w;
        if (Actual == null || !Listo)
            return;
        Activar();
        foreach (var d in Actual.Piezas)
            if (d.P.DP.Count > 0)
                Compilar(d);
        Invalidate();
        Update();
    }

    public void Mostrar(Escena e)
    {
        Limpiar();
        pesos = Array.Empty<float>();
        pose = null;
        escena = e;
        if (e == null || !Listo)
        {
            Invalidate();
            return;
        }
        Activar();
        var d = new Dibujo();
        var texs = new Dictionary<Textura, (int, bool)>();
        ColorVert = e.Mapa;
        Culling = e.Mapa;
        GL.PixelStorei(GL.UNPACK_ALIGNMENT, 1);
        var cx = new List<float>();
        var cy = new List<float>();
        var cz = new List<float>();
        foreach (var p in e.Piezas)
        {
            (int id, bool alfa) t = (0, false);
            if (p.Tex != null && !texs.TryGetValue(p.Tex, out t))
            {
                var ids = new int[1];
                GL.GenTextures(1, ids);
                GL.BindTexture(GL.TEXTURE_2D, ids[0]);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MIN_FILTER, GL.LINEAR);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_MAG_FILTER, GL.LINEAR);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_S, GL.REPEAT);
                GL.TexParameteri(GL.TEXTURE_2D, GL.TEXTURE_WRAP_T, GL.REPEAT);
                GL.TexImage2D(GL.TEXTURE_2D, 0, GL.RGBA, p.Tex.W, p.Tex.H, 0, GL.RGBA, GL.UNSIGNED_BYTE, p.Tex.Rgba);
                bool alfa = false;
                for (int i = 3; i < p.Tex.Rgba.Length; i += 4)
                    if (p.Tex.Rgba[i] < 200)
                    {
                        alfa = true;
                        break;
                    }
                t = (ids[0], alfa);
                texs[p.Tex] = t;
                d.Texs.Add(ids[0]);
            }
            var q = new PiezaD
            {
                Lista = GL.GenLists(1),
                ListaDoble = p.Dobles > 0 ? GL.GenLists(1) : 0,
                Tex = t.id,
                Alfa = t.alfa,
                Luz = Exportar.Translucida(p),
                P = p,
            };
            Compilar(q);
            d.Piezas.Add(q);
            if (e.Mapa && (Escena.EsCielo(p.Nombre) || q.Luz || p.Oculta))
                continue;
            int paso = Math.Max(1, p.T.Length / 300);
            for (int k = 0; k < p.T.Length; k += paso)
            {
                int i = p.T[k] * 3;
                cx.Add(p.P[i]);
                cy.Add(p.P[i + 1]);
                cz.Add(p.P[i + 2]);
            }
        }
        if (cx.Count > 0)
            foreach (var (L, k) in new[] { (cx, 0), (cy, 1), (cz, 2) })
            {
                L.Sort();
                int r = e.Mapa ? L.Count * 3 / 100 : 0;
                d.Min[k] = L[r];
                d.Max[k] = L[L.Count - 1 - r];
            }
        if (e.Huesos.Count > 0)
            d.Lineas = Lineas();
        Actual = d;
        frente = e.Mapa ? e.Frente() : null;
        Encuadrar();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!Listo)
        {
            e.Graphics.Clear(BackColor);
            TextRenderer.DrawText(e.Graphics, Error ?? "", Font, ClientRectangle, Color.Gainsboro);
            return;
        }
        try
        {
            Pintar();
        }
        catch (Exception ex)
        {
            Listo = false;
            Error = "El visor 3D falló: " + ex.Message;
            Invalidate();
        }
    }

    void Pintar()
    {
        Activar();
        int w = Math.Max(1, ClientSize.Width);
        int h = Math.Max(1, ClientSize.Height);
        GL.Viewport(0, 0, w, h);
        GL.ClearColor(0.105f, 0.13f, 0.20f, 1);
        GL.Clear(GL.COLOR_BUFFER_BIT | GL.DEPTH_BUFFER_BIT);
        GL.MatrixMode(GL.PROJECTION);
        GL.LoadIdentity();
        double near = Math.Max(0.005, dist / 500);
        double far = dist * 40 + 100;
        double a = near * Math.Tan(25 * Math.PI / 180);
        GL.Frustum(-a * w / h, a * w / h, -a, a, near, far);
        GL.MatrixMode(GL.MODELVIEW);
        GL.LoadIdentity();
        GL.Translatef(0, 0, -dist);
        GL.Rotatef(pitch, 1, 0, 0);
        GL.Rotatef(-yaw, 0, 1, 0);
        GL.Translatef(-centro[0], -centro[1], -centro[2]);
        GL.Enable(GL.DEPTH_TEST);
        GL.DepthFunc(GL.LEQUAL);
        GL.Disable(GL.CULL_FACE);
        if (Actual != null)
        {
            if (Culling)
                GL.Enable(GL.CULL_FACE);
            else
                GL.Disable(GL.CULL_FACE);
            for (int pas = 0; pas < 3; pas++) // 0 opaco, 1 recortado, 2 luces y sombras translúcidas
            {
                if (pas == 1)
                {
                    GL.Enable(GL.ALPHA_TEST);
                    GL.AlphaFunc(GL.GREATER, 0.4f);
                }
                if (pas == 2)
                {
                    GL.Disable(GL.ALPHA_TEST);
                    GL.Enable(GL.BLEND);
                    GL.BlendFunc(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA);
                    GL.DepthMask(0);
                }
                foreach (var p in Actual.Piezas)
                {
                    if (
                        p.P.Oculta
                        || (
                            p.Luz ? 2
                            : p.Alfa ? 1
                            : 0
                        ) != pas
                    )
                        continue;
                    if (pas == 2)
                        GL.BlendFunc(GL.SRC_ALPHA, p.P.Mezcla == 2 ? GL.ONE : GL.ONE_MINUS_SRC_ALPHA);
                    if (p.Tex != 0)
                    {
                        GL.Enable(GL.TEXTURE_2D);
                        GL.BindTexture(GL.TEXTURE_2D, p.Tex);
                    }
                    else
                        GL.Disable(GL.TEXTURE_2D);
                    bool rec = Culling && !(ColorVert && p.Alfa); // en escenarios, las tarjetas de árboles y pasto se ven por ambos lados
                    if (rec)
                        GL.Enable(GL.CULL_FACE);
                    else
                        GL.Disable(GL.CULL_FACE);
                    GL.CallList(p.Lista);
                    if (p.ListaDoble != 0)
                    {
                        GL.Enable(GL.CULL_FACE);
                        GL.CallList(p.ListaDoble);
                    }
                }
            }
            GL.DepthMask(1);
            GL.Disable(GL.BLEND);
            GL.Disable(GL.ALPHA_TEST);
            GL.Disable(GL.CULL_FACE);
            GL.Disable(GL.TEXTURE_2D);
            if (VerHuesos && Actual.Lineas != null)
            {
                GL.Disable(GL.DEPTH_TEST);
                GL.LineWidth(2);
                GL.Color3f(1f, 0.75f, 0.2f);
                GL.Begin(GL.LINES);
                for (int i = 0; i + 5 < Actual.Lineas.Length; i += 6)
                {
                    GL.Vertex3f(Actual.Lineas[i], Actual.Lineas[i + 1], Actual.Lineas[i + 2]);
                    GL.Vertex3f(Actual.Lineas[i + 3], Actual.Lineas[i + 4], Actual.Lineas[i + 5]);
                }
                GL.End();
                GL.Enable(GL.DEPTH_TEST);
            }
        }
        if (foto != null)
        {
            GL.PixelStorei(0x0D05, 1);
            GL.ReadPixels(0, 0, w, h, GL.RGBA, GL.UNSIGNED_BYTE, foto);
        }
        GL.SwapBuffers(dc);
    }

    byte[] foto;

    // Foto del modelo tal como se ve de frente, con el alto y ancho pedidos
    public Bitmap Foto(int an, int al)
    {
        if (!Listo || Actual == null)
            return null;
        int w = Math.Max(1, ClientSize.Width);
        int h = Math.Max(1, ClientSize.Height);
        bool hu = VerHuesos;
        foto = new byte[w * h * 4];
        try
        {
            VerHuesos = false;
            Pintar();
        }
        finally
        {
            VerHuesos = hu;
        }
        var r = foto;
        foto = null;
        for (int i = 3; i < r.Length; i += 4)
            r[i] = 255;
        using var todo = TexWin.ABitmap(r, w, h);
        todo.RotateFlip(RotateFlipType.RotateNoneFlipY);
        float k = Math.Min(w / (float)an, h / (float)al);
        var c = new RectangleF((w - an * k) / 2, (h - al * k) / 2, an * k, al * k);
        var b = new Bitmap(an, al);
        using var g = Graphics.FromImage(b);
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(todo, new RectangleF(0, 0, an, al), c, GraphicsUnit.Pixel);
        return b;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        ult = e.Location;
        boton = e.Button;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        boton = MouseButtons.None;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int dx = e.X - ult.X;
        int dy = e.Y - ult.Y;
        ult = e.Location;
        if (boton == MouseButtons.Left)
        {
            yaw += dx * 0.4f;
            pitch = Math.Clamp(pitch + dy * 0.4f, -89, 89);
            Invalidate();
        }
        else if (boton == MouseButtons.Right || boton == MouseButtons.Middle)
        {
            float k = dist * 0.0018f;
            double y = yaw * Math.PI / 180;
            double p = pitch * Math.PI / 180;
            float rx = (float)Math.Cos(y);
            float rz = (float)Math.Sin(y);
            centro[0] -= rx * dx * k;
            centro[2] -= rz * dx * k;
            centro[1] += (float)Math.Cos(p) * dy * k;
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        dist *= e.Delta > 0 ? 0.85f : 1.18f;
        dist = Math.Max(0.02f, dist);
        Invalidate();
    }

    protected override bool IsInputKey(Keys k) => true;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        float s = dist * 0.05f;
        double ya = yaw * Math.PI / 180;
        float fx = (float)Math.Sin(ya);
        float fz = -(float)Math.Cos(ya);
        float rx = (float)Math.Cos(ya);
        float rz = (float)Math.Sin(ya);
        switch (e.KeyCode)
        {
            case Keys.W:
                centro[0] += fx * s;
                centro[2] += fz * s;
                break;
            case Keys.S:
                centro[0] -= fx * s;
                centro[2] -= fz * s;
                break;
            case Keys.A:
                centro[0] -= rx * s;
                centro[2] -= rz * s;
                break;
            case Keys.D:
                centro[0] += rx * s;
                centro[2] += rz * s;
                break;
            case Keys.Q:
                centro[1] -= s;
                break;
            case Keys.E:
                centro[1] += s;
                break;
            case Keys.F:
                Encuadrar();
                break;
            default:
                return;
        }
        Invalidate();
    }
}
