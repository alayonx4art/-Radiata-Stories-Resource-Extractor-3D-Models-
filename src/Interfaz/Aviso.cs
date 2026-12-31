namespace RadiataTools;

// mensaje con el estilo del programa; devuelve qué botón se eligió (0 = cancelar)
class Aviso : Form
{
    int elegido;

    Aviso(string titulo, string texto, string[] botones)
    {
        Text = titulo;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Panel;
        ForeColor = Tema.Perg;
        Font = Tema.Texto(10.5f);
        int an = Tema.E(
                botones.Length > 3 ? 660
                : botones.Length > 2 ? 560
                : 470
            ),
            m = Tema.E(24),
            y = m;
        var t = new Label
        {
            Text = titulo,
            Font = Tema.Titulo(14f),
            ForeColor = Tema.Oro,
            AutoSize = true,
            Location = new Point(m, y),
        };
        Controls.Add(t);
        y += t.PreferredHeight + Tema.E(12);
        var c = new Label
        {
            Text = texto,
            AutoSize = true,
            MaximumSize = new Size(an - 2 * m, 0),
            Location = new Point(m, y),
        };
        Controls.Add(c);
        y += c.GetPreferredSize(new Size(an - 2 * m, 0)).Height + Tema.E(20);
        var fila = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Bounds = new Rectangle(m, y, an - 2 * m, Tema.E(44)),
        };
        var no = new BotonOro("Cancelar");
        no.Click += (_, _) => Close();
        fila.Controls.Add(no);
        for (int k = botones.Length - 1; k >= 0; k--)
        {
            int q = k + 1;
            var b = new BotonOro(botones[k], k == 0);
            b.Click += (_, _) =>
            {
                elegido = q;
                Close();
            };
            fila.Controls.Add(b);
            if (k == 0)
            {
                AcceptButton = b;
                Shown += (_, _) => b.Focus();
            }
        }
        Controls.Add(fila);
        CancelButton = no;
        ClientSize = new Size(an, y + Tema.E(44) + Tema.E(14));
        Paint += (_, e) =>
        {
            using var p = new Pen(Tema.OroOsc);
            e.Graphics.DrawRectangle(
                p,
                Tema.E(6),
                Tema.E(6),
                ClientSize.Width - Tema.E(12),
                ClientSize.Height - Tema.E(12)
            );
        };
    }

    public static int Ver(IWin32Window w, string titulo, string texto, params string[] botones)
    {
        using var f = new Aviso(titulo, texto, botones);
        f.ShowDialog(w);
        return f.elegido;
    }
}
