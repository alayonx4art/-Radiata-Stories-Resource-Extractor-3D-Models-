using System.Drawing.Drawing2D;

namespace RadiataTools;

// Colores y controles propios: azul noche, oro viejo y pergamino
static class Tema
{
    // escala de Windows (100 %, 125 %, 150 %…)
    static readonly float S = Medir();

    static float Medir()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return Math.Max(1f, g.DpiX / 96f);
    }

    public static int E(int v) => (int)Math.Round(v * S);

    public static readonly Color Noche = Color.FromArgb(17, 23, 40);
    public static readonly Color Panel = Color.FromArgb(24, 32, 54);
    public static readonly Color Carta = Color.FromArgb(30, 40, 67);
    public static readonly Color Borde = Color.FromArgb(92, 78, 46);
    public static readonly Color Oro = Color.FromArgb(212, 174, 92);
    public static readonly Color OroOsc = Color.FromArgb(140, 111, 54);
    public static readonly Color Perg = Color.FromArgb(238, 229, 208);
    public static readonly Color Tenue = Color.FromArgb(152, 160, 184);
    public static readonly Color Sel = Color.FromArgb(52, 68, 112);

    public static Font Titulo(float t) => new("Georgia", t, FontStyle.Bold);

    public static Font Texto(float t = 9.5f) => new("Segoe UI", t);

    // barras de desplazamiento oscuras de Windows 10/11 (si no existen, se quedan las normales)
    [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr h, string a, string b);

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", EntryPoint = "#135")]
    static extern int ModoApp(int m);

    [System.Runtime.InteropServices.DllImport("uxtheme.dll", EntryPoint = "#133")]
    static extern bool PermitirOscuro(IntPtr h, bool si);

    public static void Oscuro(Control c)
    {
        if (Environment.OSVersion.Version.Build < 18362)
            return;
        c.HandleCreated += (_, _) =>
        {
            try
            {
                ModoApp(2);
                PermitirOscuro(c.Handle, true);
                SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
            }
            catch { }
        };
    }

    // rombo dorado que se usa de viñeta
    public static void Rombo(Graphics g, int x, int y, int r, Color c)
    {
        using var b = new SolidBrush(c);
        g.FillPolygon(b, new[] { new Point(x, y - r), new Point(x + r, y), new Point(x, y + r), new Point(x - r, y) });
    }
}

class BotonOro : Button
{
    public bool Principal;

    public BotonOro(string t, bool principal = false)
    {
        Principal = principal;
        Text = t;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FlatStyle = FlatStyle.Flat;
        Font = Tema.Texto();
        Margin = new Padding(Tema.E(4), Tema.E(5), Tema.E(2), Tema.E(4));
        Padding = new Padding(Tema.E(7), Tema.E(2), Tema.E(7), Tema.E(2));
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        BackColor = principal ? Tema.Oro : Tema.Carta;
        ForeColor = principal ? Tema.Noche : Tema.Perg;
        FlatAppearance.BorderColor = Tema.OroOsc;
        FlatAppearance.MouseOverBackColor = principal ? Color.FromArgb(232, 198, 120) : Tema.Sel;
        FlatAppearance.MouseDownBackColor = Tema.OroOsc;
        if (principal)
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
    }
}

// Tarjeta con título, borde fino y esquinas doradas; se pliega con un clic en el título
class Tarjeta : Panel
{
    public readonly Panel Cuerpo = new();
    string titulo;
    public string Titulo
    {
        set
        {
            titulo = value;
            Invalidate();
        }
    }
    bool plegada;
    int alto;
    static readonly int Cab = Tema.E(30);

    public Tarjeta(string t, int altoCuerpo, bool plegar = false)
    {
        titulo = t;
        alto = altoCuerpo;
        plegada = plegar;
        DoubleBuffered = true;
        BackColor = Tema.Carta;
        ForeColor = Tema.Perg;
        Margin = new Padding(0, 0, 0, Tema.E(8));
        Cuerpo.BackColor = Tema.Carta;
        Controls.Add(Cuerpo);
        Ajustar();
        MouseClick += (_, e) =>
        {
            if (e.Y < Cab)
            {
                plegada = !plegada;
                Ajustar();
                Invalidate();
            }
        };
        Resize += (_, _) =>
        {
            Cuerpo.Bounds = new Rectangle(8, Cab + 2, Math.Max(10, Width - 16), alto);
            Invalidate();
        };
    }

    public int Alto
    {
        set
        {
            alto = value;
            Ajustar();
        }
    }

    void Ajustar()
    {
        Height = plegada ? Cab : Cab + alto + 10;
        Cuerpo.Visible = !plegada;
        Cuerpo.Bounds = new Rectangle(8, Cab + 2, Math.Max(10, Width - 16), alto);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var p = new Pen(Tema.Borde);
        g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        using var o = new Pen(Tema.Oro, 2);
        int q = 9;
        g.DrawLines(o, new[] { new Point(1, q), new Point(1, 1), new Point(q, 1) });
        g.DrawLines(o, new[] { new Point(Width - 2, q), new Point(Width - 2, 1), new Point(Width - q, 1) });
        Tema.Rombo(g, Tema.E(16), Cab / 2 + 1, Tema.E(4), Tema.Oro);
        using var f = Tema.Titulo(9.5f);
        TextRenderer.DrawText(
            g,
            titulo,
            f,
            new Rectangle(Tema.E(26), 2, Width - Tema.E(56), Cab - 2),
            Tema.Oro,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left
        );
        TextRenderer.DrawText(
            g,
            plegada ? "+" : "–",
            f,
            new Rectangle(Width - Tema.E(28), 2, Tema.E(20), Cab - 2),
            Tema.OroOsc,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter
        );
        if (!plegada)
            g.DrawLine(p, 10, Cab - 1, Width - 10, Cab - 1);
    }
}

// Deslizador fino con rombo
class Desliz : Control
{
    float v;
    public event Action<float> Cambio;
    public string Nombre;

    public Desliz(string n)
    {
        Nombre = n;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw,
            true
        );
        Height = Tema.E(24);
        BackColor = Tema.Carta;
        Font = Tema.Texto(8.75f);
        Cursor = Cursors.Hand;
    }

    public float Valor
    {
        get => v;
        set
        {
            v = Math.Clamp(value, 0, 1);
            Invalidate();
        }
    }
    int X0 => Math.Min(Tema.E(130), Width / 2);
    int X1 => Width - Tema.E(10);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        TextRenderer.DrawText(
            g,
            Nombre.Replace('_', ' '),
            Font,
            new Rectangle(0, 0, X0 - 6, Height),
            v > 0 ? Tema.Perg : Tema.Tenue,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis
        );
        int y = Height / 2;
        int x = X0 + (int)((X1 - X0) * v);
        using var a = new Pen(Tema.Borde, 3);
        using var b = new Pen(Tema.Oro, 3);
        g.DrawLine(a, X0, y, X1, y);
        if (v > 0)
            g.DrawLine(b, X0, y, x, y);
        Tema.Rombo(g, x, y, Tema.E(7), Tema.Oro);
    }

    void Poner(int x)
    {
        Valor = (x - X0) / (float)Math.Max(1, X1 - X0);
        Cambio?.Invoke(v);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.X >= X0 - 8)
            Poner(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            Poner(e.X);
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        Valor = 0;
        Cambio?.Invoke(0);
    }
}

class Lista : ListBox
{
    public Lista()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        BorderStyle = BorderStyle.None;
        BackColor = Tema.Panel;
        ForeColor = Tema.Perg;
        IntegralHeight = false;
        Font = Tema.Texto(10f);
        ItemHeight = Font.Height + Tema.E(12);
        Dock = DockStyle.Fill;
    }

    static readonly Font fc = new("Consolas", 9f);

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count)
            return;
        var en = (Entrada)Items[e.Index];
        bool s = (e.State & DrawItemState.Selected) != 0;
        var r = e.Bounds;
        using (
            var b = new SolidBrush(
                s ? Tema.Sel
                : e.Index % 2 == 0 ? Tema.Panel
                : Color.FromArgb(27, 36, 60)
            )
        )
            e.Graphics.FillRectangle(b, r);
        if (s)
            using (var o = new SolidBrush(Tema.Oro))
                e.Graphics.FillRectangle(o, r.X, r.Y, 3, r.Height);
        int w = Tema.E(en.Id >= 0x80000000u || en.Clase == "Escenario" ? 84 : 72);
        TextRenderer.DrawText(
            e.Graphics,
            en.Codigo,
            fc,
            new Rectangle(r.X + 10, r.Y, w, r.Height),
            Tema.Oro,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis
        );
        TextRenderer.DrawText(
            e.Graphics,
            en.Titulo,
            Font,
            new Rectangle(r.X + 12 + w, r.Y, r.Width - w - Tema.E(40), r.Height),
            Tema.Perg,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis
        );
        if (en.Formas > 0 && en.Clase is not ("Escenario" or "Video" or "Imagen"))
            Tema.Rombo(e.Graphics, r.Right - Tema.E(14), r.Y + r.Height / 2, Tema.E(4), Tema.Oro);
    }
}

class ColorMenu : ProfessionalColorTable
{
    public override Color MenuItemSelected => Tema.Sel;
    public override Color MenuItemBorder => Tema.OroOsc;
    public override Color ToolStripDropDownBackground => Tema.Panel;
    public override Color ImageMarginGradientBegin => Tema.Panel;
    public override Color ImageMarginGradientMiddle => Tema.Panel;
    public override Color ImageMarginGradientEnd => Tema.Panel;
    public override Color MenuItemSelectedGradientBegin => Tema.Sel;
    public override Color MenuItemSelectedGradientEnd => Tema.Sel;
    public override Color MenuItemPressedGradientBegin => Tema.Panel;
    public override Color MenuItemPressedGradientEnd => Tema.Panel;
    public override Color MenuStripGradientBegin => Tema.Noche;
    public override Color MenuStripGradientEnd => Tema.Noche;
    public override Color MenuBorder => Tema.OroOsc;
    public override Color SeparatorDark => Tema.Borde;
    public override Color CheckBackground => Tema.OroOsc;
    public override Color CheckSelectedBackground => Tema.OroOsc;
}
