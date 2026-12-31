using System.Drawing.Drawing2D;

namespace RadiataTools;

// Muestra imágenes sueltas y cuadros de video; rueda para acercar, arrastrar para mover
class Lienzo : Control
{
    Bitmap im;
    float z = 1;
    PointF c;
    bool ajustar = true;
    Point ult;
    bool fondo;
    public string Aviso = "";

    public Lienzo()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw,
            true
        );
        BackColor = Color.FromArgb(27, 33, 51);
        ForeColor = Tema.Tenue;
        Font = Tema.Texto(11f);
    }

    public void Poner(byte[] rgba, int w, int h, bool cuadros, bool conservar = false)
    {
        var v = im;
        int va = v?.Width ?? 0;
        int al = v?.Height ?? 0;
        im = rgba == null ? null : TexWin.ABitmap(rgba, w, h);
        v?.Dispose();
        fondo = cuadros;
        if (!conservar || va != w || al != h)
            ajustar = true;
        Invalidate();
    }

    public void Encuadrar()
    {
        ajustar = true;
        Invalidate();
    }

    float Ajuste() => im == null ? 1 : Math.Min((Width - 40f) / im.Width, (Height - 40f) / im.Height);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        if (im == null)
        {
            TextRenderer.DrawText(
                g,
                Aviso,
                Font,
                ClientRectangle,
                ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak
            );
            return;
        }
        if (ajustar)
        {
            z = Math.Max(0.05f, Ajuste());
            if (im.Width <= 512 && z > 1)
                z = (float)Math.Floor(z);
            c = new PointF(Width / 2f, Height / 2f);
        }
        var r = new RectangleF(c.X - im.Width * z / 2, c.Y - im.Height * z / 2, im.Width * z, im.Height * z);
        if (fondo)
        {
            int q = Tema.E(12);
            using var a = new SolidBrush(Color.FromArgb(58, 66, 92));
            using var b = new SolidBrush(Color.FromArgb(44, 51, 74));
            var v = Rectangle.Intersect(Rectangle.Round(r), ClientRectangle);
            g.FillRectangle(a, v);
            for (int y = v.Y / q * q; y < v.Bottom; y += q)
            for (int x = v.X / q * q; x < v.Right; x += q)
                if (((x / q + y / q) & 1) == 0)
                    g.FillRectangle(b, Rectangle.Intersect(new Rectangle(x, y, q, q), v));
        }
        g.InterpolationMode =
            fondo && z >= 2 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(im, r);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (im == null)
            return;
        float k = e.Delta > 0 ? 1.2f : 1 / 1.2f;
        float n = Math.Clamp(z * k, 0.05f, 40);
        if (ajustar)
            ajustar = false;
        c = new PointF(e.X + (c.X - e.X) * n / z, e.Y + (c.Y - e.Y) * n / z);
        z = n;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        ult = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.None && im != null)
        {
            ajustar = false;
            c = new PointF(c.X + e.X - ult.X, c.Y + e.Y - ult.Y);
            ult = e.Location;
            Invalidate();
        }
    }

    protected override void OnDoubleClick(EventArgs e) => Encuadrar();
}
