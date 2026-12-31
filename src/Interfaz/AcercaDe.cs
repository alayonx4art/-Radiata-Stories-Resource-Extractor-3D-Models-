using System.Diagnostics;

namespace RadiataTools;

class AcercaDe : Form
{
    public AcercaDe()
    {
        Text = "Acerca de";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(470, 330);
        BackColor = SystemColors.Control;
        ShowInTaskbar = false;
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch { }
        var titulo = new Label
        {
            Text = "Radiata Tools v3.5",
            Font = new Font("Georgia", 15f),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(10, 12, 450, 40),
        };
        var caja = new Label
        {
            Text =
                "Este programa es libre de uso para cualquiera que quiera extraer modelos, animaciones, escenarios, imágenes y videos de Radiata Stories.\n\nEste programa fue creado por alayon-x4/montblanckstar.",
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(235, 235, 235),
            Padding = new Padding(10),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9.5f),
            Bounds = new Rectangle(28, 64, 414, 128),
        };
        var credito = new Label
        {
            Text = "2026 - alayonx4",
            Font = new Font("Georgia", 10.5f, FontStyle.Bold | FontStyle.Italic),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(10, 200, 450, 24),
        };
        var juego = new LinkLabel
        {
            Text = "Radiata Stories  ·  2005: tri-Ace / Square Enix",
            Font = new Font("Georgia", 9.5f, FontStyle.Italic),
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Bounds = new Rectangle(10, 226, 450, 30),
        };
        juego.Links.Add(0, "Radiata Stories".Length);
        juego.LinkClicked += (_, _) =>
        {
            try
            {
                Process.Start(
                    new ProcessStartInfo("https://www.google.com/search?q=Radiata+Stories+PS2")
                    {
                        UseShellExecute = true,
                    }
                );
            }
            catch { }
        };
        var cerrar = new Button
        {
            Text = "Cerrar",
            Bounds = new Rectangle(180, 270, 110, 32),
            DialogResult = DialogResult.OK,
        };
        Controls.AddRange(new Control[] { titulo, caja, credito, juego, cerrar });
        AcceptButton = cerrar;
        CancelButton = cerrar;
        float k = Tema.E(100) / 100f;
        if (k > 1.01f)
            Scale(new SizeF(k, k));
    }
}
