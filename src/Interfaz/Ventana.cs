using System.Diagnostics;

namespace RadiataTools;

class Ventana : Form
{
    static readonly (string clase, string plural)[] Clases =
    {
        ("Personaje", "Personajes"),
        ("Criatura", "Criaturas"),
        ("Objeto", "Objetos"),
        ("Escenario", "Escenarios"),
        ("Efecto", "Efectos"),
        ("Imagen", "Imágenes"),
        ("Video", "Videos"),
    };
    Disco disco;
    List<Entrada> todo = new();
    Escena actual;
    Entrada selec;
    string clase = "Personaje";
    float[] cara = Array.Empty<float>();
    readonly Lista lista = new();
    readonly Lienzo lienzo = new() { Dock = DockStyle.Fill, Visible = false };
    readonly Panel pieVideo = new()
    {
        Dock = DockStyle.Bottom,
        Height = Tema.E(46),
        BackColor = Tema.Noche,
        Visible = false,
        Padding = new Padding(Tema.E(8), Tema.E(8), Tema.E(8), Tema.E(6)),
    };
    Desliz tiempo;
    readonly Label lTiempo = new()
    {
        Dock = DockStyle.Right,
        Width = Tema.E(120),
        ForeColor = Tema.Perg,
        TextAlign = ContentAlignment.MiddleRight,
        Font = Tema.Texto(10f),
    };
    readonly List<BotonOro> bModelo = new();
    readonly List<BotonOro> bImagen = new();
    readonly List<BotonOro> bVideo = new();
    List<Textura> imagen = new();
    int cualImagen;
    double pideCuadro = -1;
    bool leyendoCuadro;
    readonly string temporal = Path.Combine(Path.GetTempPath(), "RadiataTools_videos");
    readonly Visor visor = new() { Dock = DockStyle.Fill };
    readonly TextBox buscar = new()
    {
        Dock = DockStyle.Top,
        BackColor = Tema.Carta,
        ForeColor = Tema.Perg,
        BorderStyle = BorderStyle.FixedSingle,
        Font = Tema.Texto(10.5f),
        PlaceholderText = "Buscar por nombre o código…",
    };
    readonly Label info = new()
    {
        Dock = DockStyle.Bottom,
        Height = Tema.E(28),
        ForeColor = Tema.Tenue,
        BackColor = Tema.Noche,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(Tema.E(10), 0, 0, 0),
        Font = Tema.Texto(9f),
    };
    readonly ProgressBar barra = new()
    {
        Dock = DockStyle.Bottom,
        Height = Tema.E(6),
        Visible = false,
        Maximum = 1000,
    };
    readonly FlowLayoutPanel lateral = new()
    {
        Dock = DockStyle.Right,
        Width = Tema.E(330),
        BackColor = Tema.Noche,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        Padding = new Padding(Tema.E(8)),
    };
    readonly Dictionary<string, BotonOro> pest = new();
    readonly List<Desliz> desliz = new();
    readonly System.Windows.Forms.Timer tBuscar = new() { Interval = 300 },
        tHabla = new() { Interval = 95 };
    int pasoHabla;
    readonly Random azar = new();
    readonly ToolStripMenuItem mHuesos = new("Mostrar huesos") { Checked = true, CheckOnClick = true };
    readonly ToolStripMenuItem mCaras = new("Ocultar caras traseras") { CheckOnClick = true };
    BotonOro bHuesos;
    BotonOro bHablar;
    bool ajustando;
    static string Config => Path.Combine(Catalogo.Carpeta, "ruta.txt");

    public Ventana()
    {
        Text = "Radiata Tools v3.5";
        AutoScaleMode = AutoScaleMode.None;
        Width = Tema.E(1500);
        Height = Tema.E(900);
        MinimumSize = new Size(Tema.E(1040), Tema.E(620));
        var area = Screen.PrimaryScreen.WorkingArea;
        Size = new Size(Math.Min(Width, area.Width - 20), Math.Min(Height, area.Height - 20));
        MinimumSize = new Size(
            Math.Min(MinimumSize.Width, area.Width - 20),
            Math.Min(MinimumSize.Height, area.Height - 20)
        );
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Tema.Noche;
        ForeColor = Tema.Perg;
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch { }
        var menu = new MenuStrip
        {
            BackColor = Tema.Noche,
            ForeColor = Tema.Perg,
            Renderer = new ToolStripProfessionalRenderer(new ColorMenu()),
        };
        var archivo = new ToolStripMenuItem("Archivo");
        void Op(ToolStripMenuItem m, string t, Action a) => m.DropDownItems.Add(t, null, (_, _) => a());
        Op(archivo, "Abrir ISO de Radiata Stories…", () => Abrir(true));
        Op(
            archivo,
            "Volver a analizar el disco",
            () =>
            {
                if (disco != null)
                    Analizar(true);
            }
        );
        archivo.DropDownItems.Add(new ToolStripSeparator());
        Op(archivo, "Guardar .zip (DAE + texturas)…", () => Exporta("zip"));
        Op(archivo, "Guardar .glb…", () => Exporta("glb"));
        Op(archivo, "Guardar texturas…", GuardarPng);
        Op(archivo, "Guardar toda la lista…", ExportarTodos);
        Op(archivo, "Guardar fotos de la lista…", Fotos);
        archivo.DropDownItems.Add(new ToolStripSeparator());
        Op(archivo, "Salir", Close);
        var ver = new ToolStripMenuItem("Ver");
        ver.DropDownItems.Add(mHuesos);
        ver.DropDownItems.Add(mCaras);
        Op(ver, "Cielo de día", () => Cielo(1));
        Op(ver, "Cielo de noche", () => Cielo(2));
        Op(ver, "Sin cielo", () => Cielo(0));
        Op(ver, "Centrar vista (F)", visor.Encuadrar);
        Op(ver, "Girar 90° de lado", () => Girar(true));
        Op(ver, "Girar 90° de frente", () => Girar(false));
        Op(ver, "Acercar a la cara", visor.VerCara);
        mHuesos.CheckedChanged += (_, _) =>
        {
            visor.VerHuesos = mHuesos.Checked;
            bHuesos.Text = mHuesos.Checked ? "Huesos: sí" : "Huesos: no";
            visor.Invalidate();
        };
        mCaras.CheckedChanged += (_, _) =>
        {
            visor.Culling = mCaras.Checked;
            visor.Invalidate();
        };
        var ayuda = new ToolStripMenuItem("Ayuda");
        Op(
            ayuda,
            "Controles del visor",
            () =>
                MessageBox.Show(
                    this,
                    "Clic izquierdo y arrastrar: girar\nClic derecho o central: mover\nRueda: acercar o alejar\nW A S D, Q E: moverse por el escenario\nF: centrar\n\nEl rombo dorado en la lista marca a quienes pueden hablar.\nLas piezas que ocultes no se guardan.",
                    "Controles"
                )
        );
        Op(ayuda, "Revisar todos los modelos…", RevisarTodo);
        Op(ayuda, "Guardar el modelo tal como viene en el disco (.bin)…", GuardarBin);
        Op(ayuda, "Acerca de Radiata Tools…", () => new AcercaDe().ShowDialog(this));
        foreach (ToolStripItem i in ayuda.DropDownItems)
            if (i.Text.StartsWith("Revisar"))
                ((ToolStripMenuItem)i).ShortcutKeys = Keys.F9;
        foreach (var m in new[] { archivo, ver, ayuda })
        {
            m.ForeColor = Tema.Perg;
            foreach (ToolStripItem i in m.DropDownItems)
                i.ForeColor = Tema.Perg;
            menu.Items.Add(m);
        }
        // izquierda: título, pestañas, buscador y lista
        var izq = new Panel
        {
            Dock = DockStyle.Left,
            Width = Tema.E(330),
            BackColor = Tema.Panel,
            Padding = new Padding(Tema.E(8)),
        };
        var logo = new Panel
        {
            Dock = DockStyle.Top,
            Height = Tema.E(58),
            BackColor = Tema.Panel,
        };
        logo.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int cx = Tema.E(24);
            int cy = Tema.E(27);
            Tema.Rombo(g, cx, cy, Tema.E(17), Tema.OroOsc);
            Tema.Rombo(g, cx, cy, Tema.E(12), Tema.Noche);
            Tema.Rombo(g, cx, cy, Tema.E(7), Tema.Oro);
            using var f = Tema.Titulo(17f);
            TextRenderer.DrawText(
                g,
                "v3.5",
                Tema.Texto(9f),
                new Rectangle(logo.Width - Tema.E(48), Tema.E(2), Tema.E(44), Tema.E(50)),
                Tema.Tenue,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Right
            );
            TextRenderer.DrawText(
                g,
                "Radiata Tools",
                f,
                new Rectangle(Tema.E(48), Tema.E(2), logo.Width - Tema.E(50), Tema.E(50)),
                Tema.Oro,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left
            );
            using var p = new Pen(Tema.Borde);
            g.DrawLine(p, 4, Tema.E(55), logo.Width - 4, Tema.E(55));
        };
        logo.Cursor = Cursors.Hand;
        logo.Click += (_, _) => new AcercaDe().ShowDialog(this);
        var tabs = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Tema.E(148),
            ColumnCount = 2,
            RowCount = 4,
            BackColor = Tema.Panel,
            Padding = new Padding(0, Tema.E(4), 0, Tema.E(4)),
        };
        tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int k = 0; k < 4; k++)
            tabs.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
        for (int k = 0; k < Clases.Length; k++)
        {
            var (c, pl) = Clases[k];
            var b = new BotonOro(pl)
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Margin = new Padding(Tema.E(2)),
                Padding = new Padding(0),
            };
            b.Click += (_, _) =>
            {
                clase = c;
                Llenar();
            };
            pest[c] = b;
            tabs.Controls.Add(b, k % 2, k / 2);
            if (k == Clases.Length - 1)
                tabs.SetColumnSpan(b, 2);
        }
        izq.Controls.Add(lista);
        izq.Controls.Add(new Panel { Dock = DockStyle.Top, Height = Tema.E(6) });
        izq.Controls.Add(buscar);
        izq.Controls.Add(tabs);
        izq.Controls.Add(logo);
        // centro
        var tool = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Tema.E(46),
            BackColor = Tema.Noche,
            Padding = new Padding(Tema.E(4), Tema.E(2), Tema.E(4), Tema.E(2)),
            WrapContents = true,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        BotonOro Bt(string t, Action a, bool pr = false)
        {
            var b = new BotonOro(t, pr);
            b.Click += (_, _) => a();
            tool.Controls.Add(b);
            return b;
        }
        bModelo.Add(Bt("Guardar .zip (DAE)", () => Exporta("zip"), true));
        bModelo.Add(Bt("Guardar .glb", () => Exporta("glb"), true));
        bModelo.Add(Bt("Texturas", GuardarPng));
        bImagen.Add(Bt("Guardar PNG", GuardarPng, true));
        bVideo.Add(Bt("Guardar video (.mkv)", () => GuardarVideo(false), true));
        bVideo.Add(Bt("Guardar sonido (.wav)", () => GuardarVideo(true)));
        bVideo.Add(Bt("Reproducir", Reproducir));
        Bt("Toda la lista", ExportarTodos);
        bModelo.Add(Bt("Fotos", Fotos));
        bHuesos = Bt("Huesos: sí", () => mHuesos.Checked = !mHuesos.Checked);
        bModelo.Add(bHuesos);
        bModelo.Add(Bt("Girar", () => Girar(true)));
        Bt(
            "Centrar",
            () =>
            {
                visor.Encuadrar();
                lienzo.Encuadrar();
            }
        );
        tiempo = new Desliz("Mover") { Dock = DockStyle.Fill, BackColor = Tema.Noche };
        tiempo.Cambio += v => PedirCuadro(v);
        pieVideo.Controls.Add(tiempo);
        pieVideo.Controls.Add(lTiempo);
        var centro = new Panel { Dock = DockStyle.Fill };
        centro.Controls.Add(visor);
        centro.Controls.Add(lienzo);
        centro.Controls.Add(pieVideo);
        centro.Controls.Add(tool);
        Modo("Personaje");
        Controls.Add(centro);
        Controls.Add(
            new Splitter
            {
                Dock = DockStyle.Left,
                Width = Tema.E(4),
                BackColor = Tema.Noche,
            }
        );
        Controls.Add(izq);
        Controls.Add(
            new Splitter
            {
                Dock = DockStyle.Right,
                Width = Tema.E(4),
                BackColor = Tema.Noche,
            }
        );
        Controls.Add(lateral);
        Controls.Add(barra);
        Controls.Add(info);
        Controls.Add(menu);
        MainMenuStrip = menu;
        lista.SelectedIndexChanged += (_, _) =>
        {
            if (!ajustando && lista.SelectedItem is Entrada e && e != selec)
                Mostrar(e);
        };
        buscar.TextChanged += (_, _) =>
        {
            tBuscar.Stop();
            tBuscar.Start();
        };
        tBuscar.Tick += (_, _) =>
        {
            tBuscar.Stop();
            Llenar();
        };
        tHabla.Tick += (_, _) => PasoHabla();
        tAnim.Tick += (_, _) => PasoAnim();
        lateral.SizeChanged += (_, _) => AnchoCartas();
        Tema.Oscuro(lista);
        Tema.Oscuro(lateral);
        Shown += (_, _) => Abrir(false);
        FormClosed += (_, _) =>
        {
            tHabla.Stop();
            tAnim.Stop();
            disco?.Dispose();
            try
            {
                if (Directory.Exists(temporal))
                    Directory.Delete(temporal, true);
            }
            catch { }
        };
        Estado("Abre la ISO de Radiata Stories (PS2) en Archivo > Abrir.");
        Llenar();
    }

    // ---------- animaciones ----------
    readonly System.Windows.Forms.Timer tAnim = new() { Interval = 30 };
    readonly Stopwatch reloj = new();
    Clip clip;
    Anim.Lector lector;
    double cuadro;
    double desdeCuadro;
    BotonOro bAnim;
    Desliz dAnim;
    ListBox lAnim;
    bool enSitio = true;

    void PonerClip(Clip c, bool tocar)
    {
        clip = c;
        lector = c == null ? null : new Anim.Lector(actual, c, enSitio);
        cuadro = 0;
        if (c == null)
        {
            Detener();
            visor.Posar(null);
            Reloj();
            return;
        }
        if (tocar)
            Tocar();
        else
        {
            Detener();
            PosarEn(0);
        }
    }

    void Tocar()
    {
        if (clip == null)
            return;
        desdeCuadro = cuadro >= clip.Total ? 0 : cuadro;
        reloj.Restart();
        tAnim.Start();
        if (bAnim != null)
            bAnim.Text = "Parar";
    }

    void Detener()
    {
        tAnim.Stop();
        reloj.Stop();
        if (bAnim != null)
            bAnim.Text = "Animar";
    }

    void PosarEn(double f)
    {
        if (clip == null || lector == null)
            return;
        cuadro = f;
        try
        {
            visor.Posar(lector.En((float)f));
        }
        catch (Exception ex)
        {
            Detener();
            Estado("No se pudo reproducir: " + ex.Message);
        }
        Reloj();
    }

    void Reloj()
    {
        if (dAnim != null)
            dAnim.Valor = clip == null || clip.Total <= 0 ? 0 : (float)(cuadro / clip.Total);
        if (dAnim != null)
            dAnim.Nombre = clip == null ? "Tiempo" : $"Cuadro {cuadro:0} / {clip.Total:0}";
    }

    void PasoAnim()
    {
        if (clip == null || actual == null)
        {
            Detener();
            return;
        }
        if (clip.Total <= 0)
        {
            PosarEn(0);
            Detener();
            return;
        }
        PosarEn((desdeCuadro + reloj.Elapsed.TotalSeconds * Anim.Fps) % clip.Total);
    }

    string falloAnim;
    bool buscando;
    Tarjeta cAnim;
    ComboBox gAnim;
    Label vAnim;

    // las de combate y escenas están sueltas en el disco y pueden ser muchas: se buscan aparte para no trabar la ventana
    async void BuscarMas(Entrada e, Escena es)
    {
        if (es.Mapa || es.Huesos.Count == 0 || e.Id < 0x80000000u)
        {
            buscando = false;
            return;
        }
        buscando = true;
        TituloAnim(es);
        var d = disco;
        List<Clip> L = null;
        string falla = null;
        await Task.Run(() =>
        {
            try
            {
                L = Anim.Buscar(d, e, es, true, () => actual == es);
            }
            catch (Exception q)
            {
                falla = q.Message;
            }
        });
        if (actual != es || IsDisposed)
            return;
        buscando = false;
        if (falla != null)
            falloAnim = falla;
        if (L != null)
        {
            if (clip != null)
            {
                var y =
                    L.FirstOrDefault(q =>
                        q.Huella == clip.Huella && q.Huella != 0 && (q.Luego == null) == (clip.Luego == null)
                    ) ?? L.FirstOrDefault(q => q.Nombre == clip.Nombre);
                if (y != null)
                    clip = y;
            }
            es.Clips = L;
        }
        LlenarAnim(es);
    }

    void TituloAnim(Escena es)
    {
        if (cAnim == null)
            return;
        int n = es.Clips.Count(q => q.Luego == null);
        cAnim.Titulo = $"Animaciones ({n})" + (buscando ? " buscando más…" : "");
        vAnim.Text =
            falloAnim != null ? "No se pudieron leer: " + falloAnim
            : buscando ? "Buscando en el disco…"
            : "Este modelo no trae animaciones junto a él en el disco.";
        vAnim.Visible = es.Clips.Count == 0;
    }

    void LlenarAnim(Escena es)
    {
        if (lAnim == null || gAnim == null)
            return;
        ajustando = true;
        string g = gAnim.SelectedIndex > 0 ? gAnim.SelectedItem.ToString() : null;
        gAnim.Items.Clear();
        gAnim.Items.Add("Todos los grupos");
        foreach (var x in es.Clips.Select(q => q.Grupo).Distinct())
            gAnim.Items.Add($"{x}  ({es.Clips.Count(q => q.Grupo == x && q.Luego == null)})");
        int k = 0;
        if (g != null)
            for (int i = 1; i < gAnim.Items.Count; i++)
                if (gAnim.Items[i].ToString().Split("  (")[0] == g.Split("  (")[0])
                    k = i;
        gAnim.SelectedIndex = k;
        ajustando = false;
        FiltrarAnim(es);
        TituloAnim(es);
    }

    void FiltrarAnim(Escena es)
    {
        string g = gAnim.SelectedIndex > 0 ? gAnim.SelectedItem.ToString().Split("  (")[0] : null;
        ajustando = true;
        lAnim.BeginUpdate();
        lAnim.Items.Clear();
        lAnim.Items.AddRange(es.Clips.Where(q => g == null || q.Grupo == g).Cast<object>().ToArray());
        if (clip != null && lAnim.Items.Contains(clip))
            lAnim.SelectedItem = clip;
        lAnim.EndUpdate();
        ajustando = false;
    }

    void CartaAnim(Escena es)
    {
        var c = cAnim = new Tarjeta("Animaciones", Tema.E(312));
        var fila = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Tema.E(40),
            WrapContents = false,
            BackColor = Tema.Carta,
        };
        bAnim = new BotonOro("Animar", true);
        bAnim.Click += (_, _) =>
        {
            if (tAnim.Enabled)
                Detener();
            else if (clip != null)
                Tocar();
            else if (lAnim.Items.Count > 0)
                lAnim.SelectedIndex = 0;
        };
        var pose = new BotonOro("Quitar");
        pose.Click += (_, _) =>
        {
            lAnim.ClearSelected();
            PonerClip(null, false);
        };
        var sitio = new BotonOro(enSitio ? "En su lugar" : "Avanza");
        sitio.Click += (_, _) =>
        {
            enSitio = !enSitio;
            sitio.Text = enSitio ? "En su lugar" : "Avanza";
            if (clip != null)
            {
                lector = new Anim.Lector(actual, clip, enSitio);
                PosarEn(cuadro);
            }
        };
        fila.Controls.AddRange(new Control[] { bAnim, sitio, pose });
        dAnim = new Desliz("Tiempo") { Dock = DockStyle.Top, Height = Tema.E(26) };
        dAnim.Cambio += v =>
        {
            if (clip == null)
                return;
            Detener();
            PosarEn(Math.Round(v * clip.Total));
        };
        lAnim = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Tema.Noche,
            ForeColor = Tema.Perg,
            BorderStyle = BorderStyle.None,
            IntegralHeight = false,
            Font = Tema.Texto(9f),
        };
        Tema.Oscuro(lAnim);
        lAnim.SelectedIndexChanged += (_, _) =>
        {
            if (!ajustando && lAnim.SelectedItem is Clip q && q != clip)
                PonerClip(q, true);
        };
        gAnim = new ComboBox
        {
            Dock = DockStyle.Top,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Tema.Noche,
            ForeColor = Tema.Perg,
            Font = Tema.Texto(9f),
        };
        gAnim.SelectedIndexChanged += (_, _) =>
        {
            if (!ajustando)
                FiltrarAnim(es);
        };
        vAnim = new Label
        {
            Dock = DockStyle.Top,
            Height = Tema.E(40),
            ForeColor = Tema.Tenue,
            BackColor = Tema.Carta,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Tema.Texto(9f),
            Visible = false,
        };
        c.Cuerpo.Controls.Add(lAnim);
        c.Cuerpo.Controls.Add(vAnim);
        c.Cuerpo.Controls.Add(gAnim);
        c.Cuerpo.Controls.Add(dAnim);
        c.Cuerpo.Controls.Add(fila);
        lateral.Controls.Add(c);
        LlenarAnim(es);
    }

    void Estado(string t) => info.Text = t;

    void Abrir(bool preguntar)
    {
        string ruta = null;
        if (!preguntar)
            try
            {
                if (File.Exists(Config))
                {
                    ruta = File.ReadAllText(Config).Trim();
                    if (!File.Exists(ruta))
                        ruta = null;
                }
            }
            catch { }
        if (ruta == null)
        {
            if (!preguntar)
                return;
            using var dlg = new OpenFileDialog
            {
                Title = "Abrir la ISO de Radiata Stories",
                Filter = "Imagen de disco (*.iso)|*.iso|Todos los archivos (*.*)|*.*",
            };
            if (dlg.ShowDialog(this) != DialogResult.OK)
                return;
            ruta = dlg.FileName;
        }
        try
        {
            var d = new Disco(ruta);
            var cab = d.Leer(16, 2048);
            if (cab.Length < 64 || System.Text.Encoding.ASCII.GetString(cab, 1, 5) != "CD001")
            {
                d.Dispose();
                MessageBox.Show(this, "El archivo no parece una ISO de PS2.", "Radiata Tools");
                return;
            }
            disco?.Dispose();
            disco = d;
            try
            {
                Directory.CreateDirectory(Catalogo.Carpeta);
                File.WriteAllText(Config, ruta);
            }
            catch { }
            Text = "Radiata Tools v3.5 — " + Path.GetFileName(ruta);
            Analizar(false);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "No se pudo abrir: " + ex.Message, "Radiata Tools");
        }
    }

    async void Analizar(bool forzar)
    {
        var d = disco;
        List<Entrada> L = forzar ? null : Catalogo.Cargar(d);
        {
            barra.Visible = true;
            Enabled = false;
            Estado(
                L == null
                    ? "Analizando el disco (solo lectura). La primera vez tarda unos minutos…"
                    : "Preparando la lista…"
            );
            IProgress<(string, double)> pr = new Progress<(string, double)>(t =>
            {
                barra.Value = Math.Clamp((int)(t.Item2 * 1000), 0, 1000);
                Estado(t.Item1 + $" {t.Item2 * 100:0}%");
            });
            try
            {
                L = await Task.Run(() =>
                {
                    var q = L ?? Catalogo.Crear(d, (s, p) => pr.Report((s, p)));
                    Extra.Completar(d, q, forzar, (s, p) => pr.Report((s, p)));
                    return q;
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error al analizar: " + ex.Message, "Radiata Tools");
                L = new();
            }
            finally
            {
                barra.Visible = false;
                Enabled = true;
            }
        }
        todo = L;
        Llenar();
        Estado(
            string.Join(
                "  ·  ",
                Clases.Select(c => $"{todo.Count(e => e.Clase == c.clase)} {c.plural.ToLowerInvariant()}")
            )
        );
    }

    void Llenar()
    {
        string q = buscar.Text.Trim();
        bool Pasa(Entrada e) => q.Length == 0 || e.Texto().Contains(q, StringComparison.OrdinalIgnoreCase);
        foreach (var (c, pl) in Clases)
        {
            var b = pest[c];
            b.Text = $"{pl} ({todo.Count(e => e.Clase == c && Pasa(e))})";
            bool on = c == clase;
            b.BackColor = on ? Tema.Oro : Tema.Carta;
            b.ForeColor = on ? Tema.Noche : Tema.Perg;
        }
        ajustando = true;
        lista.BeginUpdate();
        lista.Items.Clear();
        lista.Items.AddRange(
            todo.Where(e => e.Clase == clase && Pasa(e))
                .OrderBy(e =>
                    e.Clase is "Escenario" or "Imagen" or "Video" ? e.Sector
                    : e.Id >= 0x80000000u ? e.Id
                    : (uint)((e.Id & 0xffff) << 8 | (e.Id >> 16 & 0xff))
                )
                .Cast<object>()
                .ToArray()
        );
        if (selec != null && lista.Items.Contains(selec))
            lista.SelectedItem = selec;
        lista.EndUpdate();
        ajustando = false;
    }

    void Mostrar(Entrada e)
    {
        tHabla.Stop();
        Detener();
        clip = null;
        lector = null;
        cuadro = 0;
        Modo(e.Clase);
        if (e.Clase == "Imagen")
        {
            MostrarImagen(e);
            return;
        }
        if (e.Clase == "Video")
        {
            MostrarVideo(e);
            return;
        }
        try
        {
            Cursor = Cursors.WaitCursor;
            selec = e;
            actual = Catalogo.Abrir(disco, e);
            falloAnim = null;
            try
            {
                actual.Clips = Anim.Buscar(disco, e, actual, false);
            }
            catch (Exception q)
            {
                actual.Clips = new();
                falloAnim = q.Message;
            }
            cara = new float[actual.Formas.Count];
            visor.Mostrar(actual);
            mCaras.Checked = visor.Culling;
            buscando = false;
            Ficha();
            BuscarMas(e, actual);
            int v = actual.Piezas.Sum(p => p.P.Length / 3);
            int t = actual.Piezas.Sum(p => p.T.Length / 3);
            Estado(
                $"{e.Codigo}  {e.Titulo}  ·  {v:N0} vértices, {t:N0} triángulos, {actual.Texturas.Count} texturas"
                    + (actual.Avisos.Count > 0 ? "  ·  " + actual.Avisos[0] : "")
            );
        }
        catch (Exception ex)
        {
            actual = null;
            visor.Mostrar(null);
            Limpiar();
            Estado("No se pudo leer: " + ex.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    // ---------- imágenes y videos ----------
    void Modo(string c)
    {
        bool im = c == "Imagen";
        bool vi = c == "Video";
        foreach (var b in bModelo)
            b.Visible = !im && !vi;
        foreach (var b in bImagen)
            b.Visible = im;
        foreach (var b in bVideo)
            b.Visible = vi;
        pieVideo.Visible = vi;
        lienzo.Visible = im || vi;
        visor.Visible = !im && !vi;
    }

    void FichaSimple(List<(string, string)> filas)
    {
        int fh = Tema.Texto().Height + 5;
        var ficha = new Tarjeta("Ficha", filas.Count * fh + 2);
        ficha.Cuerpo.Paint += (_, p) =>
        {
            using var a = Tema.Texto(8.75f);
            using var b = Tema.Texto();
            int y = 0;
            foreach (var (k, v) in filas)
            {
                TextRenderer.DrawText(
                    p.Graphics,
                    k,
                    a,
                    new Rectangle(2, y, Tema.E(108), fh),
                    Tema.Tenue,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left
                );
                TextRenderer.DrawText(
                    p.Graphics,
                    v,
                    b,
                    new Rectangle(Tema.E(112), y, ficha.Cuerpo.Width - Tema.E(112), fh),
                    Tema.Perg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis
                );
                y += fh;
            }
        };
        lateral.Controls.Add(ficha);
    }

    void MostrarImagen(Entrada e)
    {
        actual = null;
        selec = e;
        imagen = new();
        cualImagen = 0;
        try
        {
            imagen = Extra.Abrir(disco, e);
            var t = imagen[0];
            lienzo.Poner(t.Rgba, t.W, t.H, true);
            lateral.SuspendLayout();
            Limpiar();
            FichaSimple(
                new()
                {
                    ("Nombre", e.Titulo.Split("  ")[0]),
                    ("Nombre interno", e.Interno),
                    ("Tamaño", $"{t.W} × {t.H}"),
                    ("Versiones", imagen.Count.ToString()),
                    ("Sector", e.Sector.ToString("N0")),
                }
            );
            if (imagen.Count > 1)
            {
                var c = new Tarjeta(
                    $"Versiones de color ({imagen.Count})",
                    Math.Min(3, (imagen.Count + 2) / 3) * Tema.E(92) + 4
                );
                var f = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Tema.Carta,
                    AutoScroll = true,
                };
                Tema.Oscuro(f);
                for (int k = 0; k < imagen.Count; k++)
                {
                    int i = k;
                    var q = imagen[k];
                    var bm = TexWin.ABitmap(q.Rgba, q.W, q.H);
                    var pb = new PictureBox
                    {
                        Size = new Size(Tema.E(84), Tema.E(84)),
                        SizeMode = PictureBoxSizeMode.Zoom,
                        Image = bm,
                        BackColor = Tema.Noche,
                        Margin = new Padding(Tema.E(3)),
                        Cursor = Cursors.Hand,
                    };
                    pb.Disposed += (_, _) => bm.Dispose();
                    pb.Click += (_, _) =>
                    {
                        cualImagen = i;
                        lienzo.Poner(q.Rgba, q.W, q.H, true, true);
                    };
                    f.Controls.Add(pb);
                }
                c.Cuerpo.Controls.Add(f);
                lateral.Controls.Add(c);
            }
            AnchoCartas();
            lateral.ResumeLayout();
            Estado($"{e.Interno}  ·  {t.W}×{t.H}");
        }
        catch (Exception ex)
        {
            lienzo.Aviso = "No se pudo leer esta imagen.";
            lienzo.Poner(null, 0, 0, false);
            Limpiar();
            Estado("No se pudo leer: " + ex.Message);
        }
    }

    void MostrarVideo(Entrada e)
    {
        actual = null;
        selec = e;
        lienzo.Aviso = "Leyendo…";
        lienzo.Poner(null, 0, 0, false);
        tiempo.Valor = 0.25f;
        lateral.SuspendLayout();
        Limpiar();
        FichaSimple(
            new()
            {
                ("Nombre", e.Titulo),
                ("Duración", Video.Tiempo(e.Mallas)),
                ("Imagen", "640 × 448, MPEG-2"),
                (
                    "Sonido",
                    e.Comp == 1 ? "48 kHz, estéreo"
                    : e.Comp == 2 ? "sin abrir todavía"
                    : "no trae"
                ),
                ("Tamaño", Peso(e.Tam)),
                ("Sector", e.Sector.ToString("N0")),
            }
        );
        AnchoCartas();
        lateral.ResumeLayout();
        bVideo[1].Enabled = e.Comp == 1;
        Estado(
            $"{e.Titulo}  ·  {Video.Tiempo(e.Mallas)}"
                + (
                    e.Comp == 2
                        ? "  ·  El sonido de este video usa un formato propio del juego que todavía no se puede abrir; se guarda sin sonido."
                        : ""
                )
        );
        PedirCuadro(0.25);
    }

    async void PedirCuadro(double v)
    {
        pideCuadro = v;
        if (leyendoCuadro)
            return;
        leyendoCuadro = true;
        try
        {
            while (pideCuadro >= 0 && selec != null && selec.Clase == "Video")
            {
                double q = pideCuadro;
                pideCuadro = -1;
                var e = selec;
                var d = disco;
                var r = await Task.Run(() =>
                {
                    try
                    {
                        return Video.Cuadro(d, e, q);
                    }
                    catch
                    {
                        return null;
                    }
                });
                if (e != selec)
                    continue;
                if (r == null)
                {
                    lienzo.Aviso = "No hay vista previa en este punto.";
                    continue;
                }
                lienzo.Poner(r.Value.rgba, r.Value.w, r.Value.h, false, true);
                lTiempo.Text = $"{Video.Tiempo((int)(q * e.Mallas))} / {Video.Tiempo(e.Mallas)}";
            }
        }
        finally
        {
            leyendoCuadro = false;
        }
    }

    static string NombreVideo(Entrada e) => $"Radiata_{Exportar.Limpio(e.Titulo)}";

    async void GuardarVideo(bool sonido)
    {
        if (selec == null || selec.Clase != "Video")
        {
            Estado("Primero elige un video.");
            return;
        }
        var e = selec;
        using var dlg = new SaveFileDialog
        {
            Filter = sonido ? "WAV (*.wav)|*.wav" : "Video MKV (*.mkv)|*.mkv",
            FileName = NombreVideo(e) + (sonido ? ".wav" : ".mkv"),
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        if (await Sacar(e, dlg.FileName, sonido))
            Estado("Guardado: " + dlg.FileName);
    }

    async Task<bool> Sacar(Entrada e, string ruta, bool sonido)
    {
        var d = disco;
        barra.Visible = true;
        Enabled = false;
        string error = null;
        int ult = -1;
        IProgress<double> pr = new Progress<double>(p => barra.Value = Math.Clamp((int)(p * 1000), 0, 1000));
        Estado("Guardando " + e.Titulo + "…");
        Action<double> av = p =>
        {
            int q = (int)(p * 200);
            if (q != ult)
            {
                ult = q;
                pr.Report(p);
            }
        };
        await Task.Run(() =>
        {
            try
            {
                if (sonido)
                    Video.Wav(d, e, ruta, av);
                else
                    Video.Mkv(d, e, ruta, av);
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
        });
        barra.Visible = false;
        Enabled = true;
        Estado(error == null ? "Listo: " + e.Titulo : "No se guardó " + e.Titulo);
        if (error != null)
            MessageBox.Show(this, "No se pudo guardar: " + error, "Radiata Tools");
        return error == null;
    }

    async void Reproducir()
    {
        if (selec == null || selec.Clase != "Video")
            return;
        var e = selec;
        string r = Path.Combine(temporal, NombreVideo(e) + ".mkv");
        try
        {
            Directory.CreateDirectory(temporal);
        }
        catch { }
        if (!File.Exists(r) && !await Sacar(e, r, false))
            return;
        try
        {
            Process.Start(new ProcessStartInfo(r) { UseShellExecute = true });
            Estado("Abierto en tu reproductor de video. Si no se ve, prueba con VLC.");
        }
        catch
        {
            MessageBox.Show(
                this,
                "Windows no tiene con qué abrir archivos .mkv. Instala VLC y vuelve a intentarlo.",
                "Radiata Tools"
            );
        }
    }

    void AnchoCartas()
    {
        int w = lateral.Width - lateral.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2;
        foreach (Control c in lateral.Controls)
            if (c.Width != w)
                c.Width = w;
    }

    void Limpiar()
    {
        var L = lateral.Controls.Cast<Control>().ToList();
        lateral.Controls.Clear();
        foreach (var c in L)
            c.Dispose();
        desliz.Clear();
        bHablar = null;
        bAnim = null;
        dAnim = null;
        lAnim = null;
        cAnim = null;
        gAnim = null;
        vAnim = null;
    }

    static string Peso(int b) => b >= 1 << 20 ? $"{b / 1048576.0:0.00} MB" : $"{b / 1024.0:0.0} KB";

    void Ficha()
    {
        lateral.SuspendLayout();
        Limpiar();
        var e = selec;
        var es = actual;
        var filas = new List<(string, string)>
        {
            ("Nombre", e.Titulo),
            ("Nombre interno", e.Interno.Length > 0 ? e.Interno : "—"),
            ("Tipo", e.Clase),
            ("Código", e.Codigo),
            ("Sector", e.Sector.ToString("N0")),
            ("Tamaño", Peso(e.Tam)),
            ("Comprimido", Peso(e.Comp)),
            ("Mallas", es.Piezas.Select(p => p.Nombre).Distinct().Count().ToString()),
            ("Vértices", es.Piezas.Sum(p => p.P.Length / 3).ToString("N0")),
            ("Triángulos", es.Piezas.Sum(p => p.T.Length / 3).ToString("N0")),
        };
        if (e.Pagina > 0)
            filas.Insert(2, ("Libro de Amigos", $"n.º {e.Pagina}"));
        if (es.Huesos.Count > 0)
            filas.Add(("Huesos", es.Huesos.Count.ToString()));
        if (es.Formas.Count > 0)
            filas.Add((es.Mapa ? "Formas" : "Formas de cara", es.Formas.Count.ToString()));
        int fh = Tema.Texto().Height + 5;
        var ficha = new Tarjeta("Ficha", filas.Count * fh + 2);
        ficha.Cuerpo.Paint += (_, p) =>
        {
            using var a = Tema.Texto(8.75f);
            using var b = Tema.Texto();
            int y = 0;
            foreach (var (k, v) in filas)
            {
                TextRenderer.DrawText(
                    p.Graphics,
                    k,
                    a,
                    new Rectangle(2, y, Tema.E(108), fh),
                    Tema.Tenue,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left
                );
                TextRenderer.DrawText(
                    p.Graphics,
                    v,
                    b,
                    new Rectangle(Tema.E(112), y, ficha.Cuerpo.Width - Tema.E(112), fh),
                    Tema.Perg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis
                );
                y += fh;
            }
        };
        lateral.Controls.Add(ficha);
        if (!es.Mapa && (es.Clips.Count > 0 || es.Huesos.Count > 0 && e.Clase is "Personaje" or "Criatura"))
            CartaAnim(es);
        if (es.Formas.Count > 0)
        {
            var c = new Tarjeta(
                es.Mapa ? "Formas animadas" : "Cara y habla",
                Tema.E(42) + es.Formas.Count * Tema.E(25) + 4
            );
            var fila = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = Tema.E(40),
                WrapContents = false,
                BackColor = Tema.Carta,
            };
            bHablar = new BotonOro("Hablar", true);
            bHablar.Click += (_, _) =>
            {
                if (tHabla.Enabled)
                    PararHabla();
                else
                {
                    pasoHabla = 0;
                    tHabla.Start();
                    bHablar.Text = "Parar";
                }
            };
            var acercar = new BotonOro("Ver cara");
            acercar.Click += (_, _) => visor.VerCara();
            var cero = new BotonOro("Reiniciar");
            cero.Click += (_, _) =>
            {
                PararHabla();
            };
            fila.Controls.AddRange(es.Mapa ? new Control[] { cero } : new Control[] { bHablar, acercar, cero });
            for (int k = es.Formas.Count - 1; k >= 0; k--)
            {
                int i = k;
                var d = new Desliz(es.Formas[k]) { Dock = DockStyle.Top, Height = Tema.E(25) };
                d.Cambio += v =>
                {
                    if (i < cara.Length)
                    {
                        cara[i] = v;
                        visor.PonerCara(cara);
                    }
                };
                desliz.Insert(0, d);
                c.Cuerpo.Controls.Add(d);
            }
            c.Cuerpo.Controls.Add(fila);
            lateral.Controls.Add(c);
        }
        if (es.Texturas.Count > 0)
        {
            var c = new Tarjeta($"Texturas ({es.Texturas.Count})", 0, es.Mapa);
            var f = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.Carta,
                AutoScroll = true,
            };
            Tema.Oscuro(f);
            var tip = new ToolTip();
            int n = 0;
            foreach (var t in es.Texturas)
            {
                var bm = TexWin.ABitmap(t.Rgba, t.W, t.H);
                var pb = new PictureBox
                {
                    Size = new Size(Tema.E(84), Tema.E(84)),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = bm,
                    BackColor = Tema.Noche,
                    Margin = new Padding(Tema.E(3)),
                    Cursor = Cursors.Hand,
                };
                pb.Disposed += (_, _) => bm.Dispose();
                string nm = $"{Exportar.Limpio(es.Nombre)}_tex{n++}";
                tip.SetToolTip(pb, $"{t.Nombre}  {t.W}×{t.H}\nClic para guardar");
                pb.Click += (_, _) =>
                {
                    using var dlg = new SaveFileDialog { Filter = "PNG (*.png)|*.png", FileName = nm + ".png" };
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        Intentar(() => Png.Guardar(t.Rgba, t.W, t.H, dlg.FileName), dlg.FileName);
                };
                f.Controls.Add(pb);
            }
            c.Disposed += (_, _) => tip.Dispose();
            c.Cuerpo.Controls.Add(f);
            c.Alto = Math.Min(3, (es.Texturas.Count + 2) / 3) * Tema.E(92) + 4;
            lateral.Controls.Add(c);
        }
        {
            var c = new Tarjeta("Piezas", Math.Min(12, es.Piezas.Count) * (Tema.Texto().Height + 3) + 8, !es.Mapa);
            var cl = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.Carta,
                ForeColor = Tema.Perg,
                BorderStyle = BorderStyle.None,
                CheckOnClick = true,
                IntegralHeight = false,
                Font = Tema.Texto(9f),
            };
            Tema.Oscuro(cl);
            foreach (var p in es.Piezas)
                cl.Items.Add(p.Nombre == "MorphObject" ? "cara" : p.Nombre, !p.Oculta);
            cl.ItemCheck += (_, x) =>
            {
                es.Piezas[x.Index].Oculta = x.NewValue != CheckState.Checked;
                visor.Invalidate();
            };
            c.Cuerpo.Controls.Add(cl);
            lateral.Controls.Add(c);
        }
        if (es.Huesos.Count > 0)
        {
            var c = new Tarjeta($"Esqueleto ({es.Huesos.Count})", Tema.E(300), true);
            var tv = new TreeView
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.Carta,
                ForeColor = Tema.Perg,
                BorderStyle = BorderStyle.None,
                LineColor = Tema.OroOsc,
                Font = Tema.Texto(9f),
            };
            Tema.Oscuro(tv);
            var ns = es.Huesos.Select(h => new TreeNode(h.Nombre)).ToArray();
            for (int k = 0; k < ns.Length; k++)
                if (es.Huesos[k].Padre >= 0)
                    ns[es.Huesos[k].Padre].Nodes.Add(ns[k]);
                else
                    tv.Nodes.Add(ns[k]);
            tv.ExpandAll();
            c.Cuerpo.Controls.Add(tv);
            lateral.Controls.Add(c);
        }
        AnchoCartas();
        lateral.ResumeLayout();
        AnchoCartas();
        lateral.AutoScrollPosition = Point.Empty;
    }

    // ---------- hablar: alterna las bocas del juego y parpadea de vez en cuando ----------
    void PasoHabla()
    {
        if (actual == null || cara.Length == 0)
        {
            tHabla.Stop();
            return;
        }
        pasoHabla++;
        var bocas = Enumerable.Range(0, cara.Length).Where(k => actual.Formas[k].StartsWith("Boca_")).ToArray();
        int ojo = actual.Formas.IndexOf("Ojos_cerrados");
        if (bocas.Length == 0)
            return;
        foreach (int b in bocas)
            cara[b] *= 0.35f;
        if (pasoHabla % 14 < 11 && pasoHabla % 2 == 0)
            cara[bocas[azar.Next(bocas.Length)]] = 0.45f + 0.55f * (float)azar.NextDouble();
        if (ojo >= 0)
        {
            int f = pasoHabla % 34;
            cara[ojo] =
                f == 0 ? 0.6f
                : f == 1 ? 1f
                : f == 2 ? 0.5f
                : 0f;
        }
        for (int k = 0; k < cara.Length; k++)
        {
            if (cara[k] < 0.02f)
                cara[k] = 0;
            if (k < desliz.Count)
                desliz[k].Valor = cara[k];
        }
        visor.PonerCara(cara);
    }

    void PararHabla()
    {
        tHabla.Stop();
        if (bHablar != null)
            bHablar.Text = "Hablar";
        Array.Clear(cara);
        foreach (var d in desliz)
            d.Valor = 0;
        visor.PonerCara(cara);
    }

    // ---------- exportar ----------
    static string Archivo(Escena es, Entrada e) =>
        e.Clase == "Escenario" ? es.Nombre
        : e.Interno.Length > 0 ? $"{Exportar.Limpio(e.Interno)}_{e.Codigo}"
        : es.Nombre;

    static void Escribir(Escena es, string ruta, string tipo, List<Clip> clips = null, bool sitio = false)
    {
        if (tipo == "glb")
            Exportar.Glb(es, ruta, clips, sitio);
        else
            Exportar.Zip(es, ruta);
    }

    // el juego tiene un cielo de día y otro de noche encimados y los mezcla según la hora
    void Cielo(int cual)
    {
        if (actual == null || !actual.Mapa)
            return;
        var c = actual.Piezas.Where(p => Escena.EsCielo(p.Nombre)).ToList();
        if (c.Count == 0)
            return;
        foreach (var p in c)
        {
            bool nubes = p.Nombre.Contains("cloud", StringComparison.OrdinalIgnoreCase);
            p.Oculta = !(cual == 1 ? !Escena.EsNoche(p.Nombre) : cual == 2 && (Escena.EsNoche(p.Nombre) || nubes));
        }
        if (cual == 2 && c.All(p => p.Oculta))
            foreach (var p in c)
                p.Oculta = false;
        Ficha();
        visor.Invalidate();
    }

    void Girar(bool ladeado)
    {
        if (actual == null)
            return;
        PararHabla();
        Detener();
        clip = null;
        lector = null;
        cuadro = 0;
        lAnim?.ClearSelected();
        Reloj();
        actual.Girar(ladeado);
        visor.Mostrar(actual);
        mCaras.Checked = visor.Culling;
    }

    void Intentar(Action a, string ruta)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            a();
            Estado("Guardado: " + ruta);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "No se pudo guardar: " + ex.Message, "Radiata Tools");
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    async void Exporta(string tipo)
    {
        if (actual == null)
        {
            Estado("Primero elige algo de la lista.");
            return;
        }
        if (tipo == "glb" && buscando)
        {
            MessageBox.Show(
                this,
                "Todavía estoy buscando sus animaciones en el disco. Espera un momento y vuelve a intentarlo.",
                "Radiata Tools"
            );
            return;
        }
        string f = tipo == "glb" ? "GLB (*.glb)|*.glb" : "ZIP con el DAE y sus texturas (*.zip)|*.zip";
        if (selec.Clase == "Personaje")
        {
            bool cara = actual.Formas.Count > 0;
            if (
                tipo == "zip"
                && (cara || actual.Clips.Count > 0)
                && Aviso.Ver(
                    this,
                    "Guardar en DAE",
                    "El formato DAE no guarda las expresiones faciales ni las animaciones. El personaje sale en su pose normal, con sus huesos y sus texturas.\n\n¿Quieres guardarlo así?",
                    "Guardar"
                ) != 1
            )
                return;
            if (
                tipo == "glb"
                && actual.Clips.Count == 0
                && Aviso.Ver(
                    this,
                    "Guardar en GLB",
                    cara
                        ? "El formato GLB contiene las expresiones faciales del personaje. Guárdalo así si quieres moverle la boca, los ojos y los gestos en Blender."
                        : "Este personaje no tiene expresiones faciales en el juego (no todos tienen). Se guarda con su modelo, sus huesos y sus texturas.",
                    "Guardar"
                ) != 1
            )
                return;
        }
        List<Clip> cl = null;
        if (tipo == "glb" && actual.Clips.Count > 0)
        {
            string lugar = enSitio
                ? "Saldrán en su lugar, sin avanzar. Eso se cambia con el botón «En su lugar»."
                : "Saldrán avanzando, como en el juego. Eso se cambia con el botón «Avanza».";
            int n = actual.Clips.Count;
            string quien =
                (
                    actual.Formas.Count > 0
                        ? "El GLB lleva el modelo, sus huesos, sus texturas y las expresiones de la cara. "
                        : "El GLB lleva el modelo, sus huesos y sus texturas. "
                )
                + $"También puede llevar sus {n - actual.Clips.Count(q => q.Luego != null)} animaciones."
                + (
                    n > 250
                        ? $" Con todas, el archivo pesará unos {Math.Max(5, actual.Clips.Sum(z => z.Total) * actual.Huesos.Count / 173000f):0} MB y Blender puede tardar cerca de un minuto en abrirlo."
                        : ""
                )
                + $"\n\n{lugar}"
                + (clip != null ? $"\n\nElegida: {clip.Nombre}" : "");
            string gr =
                gAnim != null && gAnim.SelectedIndex > 0 ? gAnim.SelectedItem.ToString().Split("  (")[0] : clip?.Grupo;
            if (actual.Clips.Select(z => z.Grupo).Distinct().Count() < 2)
                gr = null;
            var op = new List<string> { "Con todas" };
            if (gr != null)
                op.Add($"Solo {gr}");
            if (clip != null)
                op.Add("Solo la elegida");
            op.Add("Ninguna");
            int q = Aviso.Ver(this, "Guardar en GLB", quien, op.ToArray());
            if (q == 0)
                return;
            string el = op[q - 1];
            if (q == 1)
                cl = actual.Clips;
            else if (el == "Solo la elegida")
                cl = new() { clip };
            else if (el != "Ninguna")
                cl = actual.Clips.Where(z => z.Grupo == gr).ToList();
        }
        using var dlg = new SaveFileDialog { Filter = f, FileName = Archivo(actual, selec) + "." + tipo };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        string fin =
            tipo == "glb" ? "   ·   En Blender, marca Merge Vertices al importarlo para que la malla salga unida." : "";
        if (cl == null || cl.Count < 20)
        {
            Intentar(() => Escribir(actual.Visible(), dlg.FileName, tipo, cl, enSitio), dlg.FileName + fin);
            return;
        }
        // con muchas animaciones tarda: se guarda aparte, con barra de avance
        PararHabla();
        Detener();
        var vis = actual.Visible();
        bool sitio = enSitio;
        string ruta = dlg.FileName;
        string error = null;
        barra.Visible = true;
        barra.Value = 0;
        Enabled = false;
        IProgress<double> pr = new Progress<double>(v =>
        {
            barra.Value = Math.Clamp((int)(v * 1000), 0, 1000);
            Estado($"Guardando {cl.Count} animaciones… {v * 100:0}%");
        });
        await Task.Run(() =>
        {
            try
            {
                Exportar.Glb(vis, ruta, cl, sitio, v => pr.Report(v));
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
        });
        barra.Visible = false;
        Enabled = true;
        if (error != null)
            MessageBox.Show(this, "No se pudo guardar: " + error, "Radiata Tools");
        else
            Estado(
                $"Guardado con {cl.Count} animaciones ({new FileInfo(ruta).Length / 1048576.0:0.0} MB): {ruta}{fin}"
            );
    }

    void GuardarBin()
    {
        if (selec == null || disco == null || selec.Clase is "Imagen" or "Video")
        {
            Estado("Primero elige algo de la lista.");
            return;
        }
        using var dlg = new SaveFileDialog
        {
            Filter = "Bloque del juego (*.bin)|*.bin",
            FileName = $"{Exportar.Limpio(selec.Titulo)}_{selec.Codigo}.bin",
        };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            Intentar(() => File.WriteAllBytes(dlg.FileName, Catalogo.Bloque(disco, selec)), dlg.FileName);
    }

    async void RevisarTodo()
    {
        if (disco == null || todo.Count == 0)
        {
            Estado("Primero abre la ISO.");
            return;
        }
        using var dlg = new SaveFileDialog
        {
            Title = "Dónde guardar el resultado",
            Filter = "ZIP (*.zip)|*.zip",
            FileName = "Radiata_revision.zip",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        PararHabla();
        var d = disco;
        var L = todo.Where(e => e.Clase is not ("Imagen" or "Video")).ToList();
        string ruta = dlg.FileName;
        barra.Visible = true;
        Enabled = false;
        IProgress<int> pr = new Progress<int>(n =>
        {
            barra.Value = n * 1000 / L.Count;
            Estado($"Revisando {n} de {L.Count}…");
        });
        var mal = new List<(Entrada e, string t)>();
        string error = null;
        int dentro = 0;
        await Task.Run(() =>
        {
            int n = 0;
            foreach (var e in L)
            {
                try
                {
                    var f = Catalogo.Revisar(e, Catalogo.Abrir(d, e));
                    if (f.Count > 0)
                        mal.Add((e, string.Join("; ", f)));
                }
                catch (Exception ex)
                {
                    mal.Add((e, "no se pudo leer: " + ex.Message));
                }
                pr.Report(++n);
            }
            try
            {
                // el resultado y, junto a él, los modelos con problemas tal como vienen en el disco (hasta unos 28 MB; los escenarios al final)
                using var fs = File.Create(ruta);
                using var z = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create);
                var no = new List<string>();
                foreach (
                    var (e, _) in mal.OrderBy(m =>
                        m.e.Clase switch
                        {
                            "Personaje" => 0,
                            "Criatura" => 1,
                            "Objeto" => 2,
                            "Efecto" => 3,
                            _ => 4,
                        }
                    )
                )
                {
                    if (fs.Position + e.Comp > 28 << 20)
                    {
                        no.Add(e.Codigo);
                        continue;
                    }
                    try
                    {
                        var b = Catalogo.Bloque(d, e);
                        using (
                            var s = z.CreateEntry(
                                    $"modelos/{e.Clase}_{e.Codigo}_{Exportar.Limpio(e.Titulo)}.bin",
                                    System.IO.Compression.CompressionLevel.Optimal
                                )
                                .Open()
                        )
                            s.Write(b);
                        dentro++;
                    }
                    catch
                    {
                        no.Add(e.Codigo);
                    }
                }
                using var w = new StreamWriter(
                    z.CreateEntry("Radiata_revision.txt").Open(),
                    new System.Text.UTF8Encoding(true)
                );
                w.Write(
                    $"Radiata Tools v3.5 - revisión de {L.Count} modelos\r\nCon algo raro: {mal.Count}\r\nIncluidos en modelos: {dentro}\r\n\r\n"
                );
                foreach (var (e, t) in mal)
                    w.Write($"{e.Clase, -10} {e.Codigo, -10} {e.Titulo, -24} {t}\r\n");
                if (no.Count > 0)
                    w.Write("\r\nNo cupieron: " + string.Join(", ", no) + "\r\n");
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
        });
        barra.Visible = false;
        Enabled = true;
        if (error != null)
        {
            MessageBox.Show(this, "No se pudo guardar: " + error, "Radiata Tools");
            return;
        }
        Estado($"Revisión lista: {mal.Count} de {L.Count} con algo raro. Resultado en {ruta}");
    }

    void GuardarPng()
    {
        if (selec != null && selec.Clase == "Imagen" && imagen.Count > 0)
        {
            var t = imagen[Math.Min(cualImagen, imagen.Count - 1)];
            using var sd = new SaveFileDialog
            {
                Filter = "PNG (*.png)|*.png",
                FileName = $"{t.Nombre}_{selec.Codigo}.png",
            };
            if (sd.ShowDialog(this) == DialogResult.OK)
                Intentar(() => Png.Guardar(t.Rgba, t.W, t.H, sd.FileName), sd.FileName);
            return;
        }
        if (actual == null)
        {
            Estado("Primero elige algo de la lista.");
            return;
        }
        using var dlg = new FolderBrowserDialog { Description = "Carpeta para las texturas" };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            Intentar(() => Exportar.Pngs(actual, dlg.SelectedPath), dlg.SelectedPath);
    }

    // Láminas con una foto, el código y el nombre de cada modelo de la lista, para encontrarlos de un vistazo
    async void Fotos()
    {
        if (disco == null)
            return;
        var L = lista.Items.Cast<Entrada>().Where(e => e.Clase is not ("Imagen" or "Video")).ToList();
        if (L.Count == 0)
        {
            Estado("Abre una lista de modelos para sacarles fotos.");
            return;
        }
        using var dlg = new SaveFileDialog
        {
            Title = "Dónde guardar las fotos",
            Filter = "ZIP (*.zip)|*.zip",
            FileName = $"Radiata_fotos_{Clases.First(c => c.Item1 == clase).Item2}.zip",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        PararHabla();
        Modo(clase);
        var d = disco;
        const int CO = 8;
        const int FI = 5;
        const int AN = 200;
        const int AL = 264;
        const int PIE = 44;
        barra.Visible = true;
        Enabled = false;
        string error = null;
        int n = 0;
        int fallas = 0;
        Bitmap hoja = null;
        Graphics g = null;
        using var f1 = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        using var f2 = new Font("Segoe UI", 13, GraphicsUnit.Pixel);
        try
        {
            using var fs = File.Create(dlg.FileName);
            using var z = new System.IO.Compression.ZipArchive(fs, System.IO.Compression.ZipArchiveMode.Create);
            int pag = 0;
            void Cerrar()
            {
                if (hoja == null)
                    return;
                g.Dispose();
                using var ms = new MemoryStream();
                hoja.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                hoja.Dispose();
                hoja = null;
                using var s = z.CreateEntry(
                        $"{clase}_{++pag:00}.jpg",
                        System.IO.Compression.CompressionLevel.NoCompression
                    )
                    .Open();
                s.Write(ms.ToArray());
            }
            foreach (var e in L)
            {
                int k = n % (CO * FI);
                if (k == 0)
                {
                    Cerrar();
                    int filas = Math.Min(FI, (L.Count - n + CO - 1) / CO);
                    hoja = new Bitmap(CO * AN, filas * (AL + PIE));
                    g = Graphics.FromImage(hoja);
                    g.Clear(Tema.Noche);
                }
                int x = k % CO * AN;
                int y = k / CO * (AL + PIE);
                try
                {
                    var es = await Task.Run(() => Catalogo.Abrir(d, e));
                    visor.Mostrar(es);
                    using var b = visor.Foto(AN - 4, AL - 4);
                    if (b != null)
                        g.DrawImage(b, x + 2, y + 2, AN - 4, AL - 4);
                }
                catch
                {
                    fallas++;
                }
                TextRenderer.DrawText(
                    g,
                    e.Codigo,
                    f1,
                    new Rectangle(x + 2, y + AL, AN - 4, 20),
                    Tema.Oro,
                    TextFormatFlags.HorizontalCenter
                );
                TextRenderer.DrawText(
                    g,
                    e.Titulo,
                    f2,
                    new Rectangle(x + 2, y + AL + 19, AN - 4, 20),
                    Tema.Perg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis
                );
                n++;
                if (n % 4 == 0 || n == L.Count)
                {
                    barra.Value = n * 1000 / L.Count;
                    Estado($"Tomando fotos: {n} de {L.Count}…");
                    await Task.Delay(1);
                }
            }
            Cerrar();
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }
        finally
        {
            if (hoja != null)
            {
                g.Dispose();
                hoja.Dispose();
            }
            barra.Visible = false;
            Enabled = true;
        }
        if (selec != null)
            Mostrar(selec);
        else
            visor.Mostrar(null);
        if (error != null)
            MessageBox.Show(this, "No se pudieron guardar las fotos: " + error, "Radiata Tools");
        else
            Estado($"Listo: {n - fallas} fotos en {dlg.FileName}");
    }

    async void ExportarTodos()
    {
        if (disco == null)
            return;
        var L = lista.Items.Cast<Entrada>().ToList();
        if (L.Count == 0)
            return;
        string tipo = "zip";
        bool animados = false;
        bool sitio = enSitio;
        if (clase is "Personaje" or "Criatura")
        {
            int q = Aviso.Ver(
                this,
                "Guardar toda la lista",
                $"Vas a guardar {L.Count} modelos. ¿En qué formato los quieres?\n\nEl GLB trae las expresiones faciales de los que tienen; el DAE no. Los GLB animados llevan además todas sus animaciones: tardan bastante más y pueden ocupar varios GB, sobre todo por los trajes de Jack.",
                "En GLB",
                "GLB animados",
                "En ZIP (DAE)"
            );
            if (q == 0)
                return;
            tipo = q == 3 ? "zip" : "glb";
            animados = q == 2;
        }
        if (clase == "Efecto")
        {
            int q = Aviso.Ver(
                this,
                "Guardar toda la lista",
                $"Vas a guardar {L.Count} efectos. ¿En qué formato los quieres?\n\nEl GLB ya trae puesto el brillo para Blender. El DAE no.",
                "En GLB",
                "En ZIP (DAE)"
            );
            if (q == 0)
                return;
            tipo = q == 1 ? "glb" : "zip";
        }
        if (
            clase == "Video"
            && Aviso.Ver(
                this,
                "Guardar todos los videos",
                $"Son {L.Count} videos y ocupan unos {L.Sum(e => (long)e.Tam) / 1048576:N0} MB. ¿Los guardamos todos?",
                "Guardar"
            ) != 1
        )
            return;
        using var dlg = new FolderBrowserDialog
        {
            Description = $"Elige la carpeta donde se guardarán los {L.Count} archivos",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        PararHabla();
        string dir = dlg.SelectedPath;
        var d = disco;
        barra.Visible = true;
        Enabled = false;
        int ok = 0;
        IProgress<int> pr = new Progress<int>(n =>
        {
            barra.Value = n * 1000 / L.Count;
            Estado($"Guardando {n} de {L.Count}…");
        });
        await Task.Run(() =>
        {
            int n = 0;
            foreach (var e in L)
            {
                try
                {
                    if (e.Clase == "Imagen")
                    {
                        foreach (var t in Extra.Abrir(d, e))
                            Png.Guardar(
                                t.Rgba,
                                t.W,
                                t.H,
                                Path.Combine(dir, $"{e.Titulo.Split("  ")[0].Replace(' ', '_')}_{t.Nombre}.png")
                            );
                        ok++;
                        pr.Report(++n);
                        continue;
                    }
                    if (e.Clase == "Video")
                    {
                        Video.Mkv(d, e, Path.Combine(dir, NombreVideo(e) + ".mkv"));
                        ok++;
                        pr.Report(++n);
                        continue;
                    }
                    var es = Catalogo.Abrir(d, e);
                    Escribir(
                        es.Visible(),
                        Path.Combine(dir, Archivo(es, e) + "." + tipo),
                        tipo,
                        animados ? Anim.Buscar(d, e, es) : null,
                        sitio
                    );
                    ok++;
                }
                catch { }
                pr.Report(++n);
            }
        });
        barra.Visible = false;
        Enabled = true;
        Estado($"Listo: {ok} de {L.Count} guardados en {dir}");
    }
}
