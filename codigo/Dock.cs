using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BarIsland;

/// <summary>A barra nova. A janela ocupa a borda inteira da tela, mas as partes transparentes deixam o clique passar.</summary>
public class Dock : Window
{
    internal class Item
    {
        public string Nome, Alvo;
        public Atalho Fixado;
        public List<Janela> Abertas = new();
        public Button Botao;
        public Border Marca;
        public ScaleTransform Escala;
        public RotateTransform Giro;
        public TranslateTransform Pulo;
        public double Zoom = 1;
        public (bool, double) Estado = (false, -1); // último desenho da marca
    }

    readonly Config cfg;
    readonly Barra barra;
    readonly DispatcherTimer lento = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly DispatcherTimer rapido = new() { Interval = TimeSpan.FromMilliseconds(70) };
    readonly DispatcherTimer reserva = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly Border caixa = new() { SnapsToDevicePixels = true };
    readonly TranslateTransform desliza = new();
    readonly ScaleTransform encolhe = new();
    internal readonly Canvas grupo = new(), festa = new() { IsHitTestVisible = false };
    readonly Border auraBase = new();
    internal readonly Border aura = new() { IsHitTestVisible = false, CacheMode = new BitmapCache() };
    readonly Border luz = new() { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
    readonly RotateTransform giro = new() { CenterX = .5, CenterY = .5 };
    readonly DispatcherTimer brilho = new() { Interval = TimeSpan.FromSeconds(6) };
    internal readonly Previa previa = new();
    /// <summary>Botões de música: -1 volta, 0 toca ou pausa, 1 pula.</summary>
    public Action<int> Musica = _ => { };
    // A janela tem sempre a mesma grossura; só muda quando a barra troca de lado
    const double Faixa = 330;
    (string borda, double w, double h) janela;
    Size medida;
    double px, py; // canto da barra dentro da janela
    Item sobre, clicado; DateTime sobreDesde, foraDesde;
    bool girando;
    internal bool Coberta { get; private set; }
    internal List<Item> itens = new();
    TextBlock hora, data, som, bateria;
    IntPtr hwnd;
    bool pedido, fechada;
    int volta;
    (int borda, int px) reservado;
    static readonly int explorerVoltou = Barra.RegisterWindowMessage("TaskbarCreated");
    string desenho;
    double cel;
    bool recolhida, arrastando, mudou, pedidoEsconder;
    Point inicio;  // onde o arrasto começou
    double pega;   // distância entre o mouse e o meio da barra
    DateTime saiu = DateTime.MaxValue;
    ContextMenu menu;
    public bool Teste;

    DockCfg D => cfg.Dock;
    bool Vertical => D.Borda is "esquerda" or "direita";
    double Grossura => cel + 2 * Math.Max(D.Folga, D.ContornoPx);

    public Dock(Config c, Barra b)
    {
        cfg = c; barra = b;
        Title = "Barra nova";
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = null;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        Foreground = Brushes.White; FontFamily = new FontFamily("Segoe UI"); FontSize = 12;
        grupo.RenderTransform = new TransformGroup { Children = { encolhe, desliza } };
        aura.Child = auraBase;
        grupo.Children.Add(aura); grupo.Children.Add(caixa); grupo.Children.Add(luz);
        // Canvas não espreme nem corta a barra enquanto ela muda de tamanho
        Content = new Canvas { Children = { grupo, festa } };
        caixa.AllowDrop = true;
        caixa.Drop += (_, e) => Soltou(e);
        caixa.MouseLeave += (_, _) => Ampliar(null);
        brilho.Tick += (_, _) => PassarLuz();
        // Compara com a última medida, porque o tamanho pode voltar ao de antes sem avisar
        caixa.LayoutUpdated += (_, _) => { if (Math.Abs(caixa.ActualWidth - medida.Width) > 0.5 || Math.Abs(caixa.ActualHeight - medida.Height) > 0.5) Posicionar(); };
        caixa.MouseLeftButtonDown += (_, _) => { 
            inicio = Mouse();
            pega = Vertical ? inicio.Y - py - caixa.ActualHeight / 2 : inicio.X - px - caixa.ActualWidth / 2;
            arrastando = true; mudou = false; caixa.CaptureMouse(); caixa.Cursor = Cursors.SizeAll;
        };
        caixa.MouseMove += (_, e) => { if (arrastando) Arrastar(); else Ampliar(e.GetPosition(caixa)); };
        caixa.MouseLeftButtonUp += (_, _) => caixa.ReleaseMouseCapture();
        caixa.LostMouseCapture += (_, _) =>
        {
            if (!arrastando) return;
            arrastando = false; caixa.Cursor = null;
            if (mudou) { cfg.Salvar(); Reservar(); }
        };
        caixa.MouseRightButtonUp += (_, e) => { e.Handled = true; MenuDaBarra(); };
        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            // Fora do Alt+Tab e sem roubar o foco da janela em uso
            Barra.SetWindowLong(hwnd, -20, Barra.GetWindowLong(hwnd, -20) | 0x80 | 0x08000000);
            // Clicar na barra não tira o foco da janela em uso (WM_MOUSEACTIVATE -> MA_NOACTIVATE)
            HwndSource.FromHwnd(hwnd).AddHook((IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) =>
            {
                // Resolução mudou ou o Explorer reiniciou: refaz tamanho, lugar e espaço reservado
                if (m == 0x7E || m == explorerVoltou) { reservado = default; Dispatcher.BeginInvoke(Montar, DispatcherPriority.Background); }
                if (m != 0x21) return IntPtr.Zero;
                ok = true;
                return (IntPtr)3;
            });
            Montar();
        };
        lento.Tick += (_, _) => Atualizar();
        rapido.Tick += (_, _) => Vigiar();
        reserva.Tick += (_, _) => { reserva.Stop(); ReservarAgora(); };
        barra.Mudou += Pintar;
        lento.Start(); rapido.Start();
        Closed += (_, _) =>
        {
            fechada = true;
            lento.Stop(); rapido.Stop(); reserva.Stop(); brilho.Stop();
            previa.Close();
            barra.Mudou -= Pintar;
            Barra.Reservar(hwnd, 3, 0);
        };
    }

    // ---------- desenho ----------
    /// <summary>Pede para refazer a barra. Vários pedidos seguidos (arrastar um controle) viram um só.</summary>
    public void Remontar()
    {
        if (pedido) return;
        pedido = true;
        Dispatcher.BeginInvoke(() => { pedido = false; if (hwnd != IntPtr.Zero && !fechada) Montar(); }, DispatcherPriority.Background);
    }

    /// <summary>Refaz a barra com as opções atuais.</summary>
    public void Montar()
    {
        desenho = null;
        Atualizar();
        Reservar();
    }

    void Atualizar()
    {
        bool some = !Teste && (pedidoEsconder || barra.Espiando || Barra.JanelaDaFrente() == Barra.Frente.TelaCheia);
        var vis = some ? Visibility.Collapsed : Visibility.Visible;
        if (grupo.Visibility != vis) { grupo.Visibility = vis; previa.Esconder(); Animados(); }
        // Fora da vista não há o que atualizar; ao aparecer, atualiza na hora
        if (desenho != null && (some || (recolhida && D.AutoOcultar))) return;

        var abertas = Janelas.Listar();
        var novos = D.Fixados.Select(f => new Item { Nome = f.Nome, Alvo = f.Alvo, Fixado = f }).ToList();
        foreach (var j in abertas)
        {
            var it = novos.FirstOrDefault(i => Janelas.Pertence(j, i.Alvo));
            if (it == null) novos.Add(it = new Item { Alvo = j.Alvo, Nome = Programas.Nome(j.Alvo, j.Titulo) });
            it.Abertas.Add(j);
        }
        // Mantém a ordem em que os programas foram abertos
        var ordem = itens.Select(i => i.Alvo).ToList();
        novos = novos.OrderBy(i => i.Fixado != null ? -1 : ordem.IndexOf(i.Alvo) is >= 0 and var n ? n : int.MaxValue).ToList();

        string d = string.Join("|", novos.Select(i => i.Alvo + (i.Fixado != null)));
        bool desenhou = d != desenho;
        if (!desenhou)
            for (int i = 0; i < novos.Count; i++) { itens[i].Abertas = novos[i].Abertas; itens[i].Nome = novos[i].Nome; }
        else { itens = novos; desenho = d; Desenhar(); }

        var frente = Barra.GetForegroundWindow();
        foreach (var i in itens)
        {
            i.Botao.ToolTip = D.Previa && i.Abertas.Count > 0 ? null : i.Abertas.Count == 1 ? i.Abertas[0].Titulo : i.Nome;
            bool ativa = i.Abertas.Any(j => j.H == frente);
            i.Marca.Visibility = i.Abertas.Count > 0 && D.Marca != "nenhuma" ? Visibility.Visible : Visibility.Hidden;
            double t = D.Marca == "linha" ? cel * (ativa ? 0.8 : 0.45) : ativa ? 16 : i.Abertas.Count > 1 ? 10 : 5;
            if (i.Estado == (ativa, t)) continue;
            i.Estado = (ativa, t);
            if (Vertical) i.Marca.Height = t; else i.Marca.Width = t;
            if (ativa) i.Marca.SetResourceReference(Border.BackgroundProperty, "Destaque"); else i.Marca.Background = Brushes.Silver;
        }

        if (!desenhou) Textos();
        if (!some && !Teste && menu == null) Barra.SetWindowPos(hwnd, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
    }

    void Textos()
    {
        if (hora != null) { hora.Text = DateTime.Now.ToString((D.Hora12 ? "h" : "HH") + ":mm" + (D.Segundos ? ":ss" : "") + (D.Hora12 ? " tt" : ""), System.Globalization.CultureInfo.InvariantCulture); data.Text = DateTime.Now.ToString("dd/MM"); }
        if (som != null && (som.Text == "" || volta++ % 3 == 0))
        {
            var v = Volume.Ler();
            som.Text = v == null || v.Value.mudo ? "\uE74F" : "\uE767";
            var p = System.Windows.Forms.SystemInformation.PowerStatus;
            bateria.Text = p.BatteryLifePercent <= 1 ? $"{p.BatteryLifePercent * 100:0}%" : "";
        }
    }

    void Desenhar()
    {
        double tw = SystemParameters.PrimaryScreenWidth, th = SystemParameters.PrimaryScreenHeight;
        double comprimento = (Vertical ? th : tw) - 2 * D.Margem;
        // Se não couber tudo, diminui os ícones em vez de cortar
        int qtd = itens.Count + new[] { D.Iniciar, D.Pesquisa, D.BotaoTarefas, D.BotaoMesa, D.BotaoLixeira }.Count(x => x) + (D.BotaoMusica ? 2 : 0);
        double extra = Vertical ? 150 : 210;
        cel = Math.Clamp((comprimento - extra) / Math.Max(1, qtd) - D.Espaco, 20, D.Tamanho);

        Foreground = D.TextoEscuro ? new SolidColorBrush(Color.FromRgb(20, 20, 24)) : Brushes.White;
        var lugar = (D.Borda, tw, th);
        if (janela != lugar)
        {
            // Troca de lado: esconde na hora, muda tudo e só mostra depois de redesenhar
            janela = lugar;
            Cobrir(true);
            Width = Vertical ? Faixa : tw; Height = Vertical ? th : Faixa;
            Left = D.Borda == "direita" ? tw - Faixa : 0;
            Top = D.Borda == "baixo" ? th - Faixa : 0;
            Dispatcher.BeginInvoke(() =>
            {
                if (fechada) return;
                bool fica = recolhida && D.AutoOcultar;
                Deslizar(true, true);
                Cobrir(false);
                if (!fica) Deslizar(false);
            }, DispatcherPriority.ContextIdle);
        }

        var dir = Vertical ? Orientation.Vertical : Orientation.Horizontal;
        var meio = new StackPanel { Orientation = dir };
        if (D.Iniciar)
        {
            FrameworkElement g;
            if (D.IniciarEstilo is "quadrados" or "bolinhas")
            {
                var u = new UniformGrid { Rows = 2, Columns = 2, Width = cel * 0.5, Height = cel * 0.5 };
                for (int i = 0; i < 4; i++)
                {
                    var q = new Border { CornerRadius = new CornerRadius(cel * (D.IniciarEstilo == "bolinhas" ? 0.15 : 0.05)), Margin = new Thickness(cel * 0.02) };
                    q.SetResourceReference(Border.BackgroundProperty, "Destaque");
                    u.Children.Add(q);
                }
                g = u;
            }
            else
            {
                g = Glifo(D.IniciarEstilo switch { "casa" => "\uE80F", "estrela" => "\uE735", "coracao" => "\uEB52", "raio" => "\uE945", _ => "\uE7FC" }, cel * 0.5);
                g.SetResourceReference(TextBlock.ForegroundProperty, "Destaque");
            }
            meio.Children.Add(Botao(g, "Iniciar", () => Janelas.Win(0)));
        }
        if (D.Pesquisa) meio.Children.Add(Botao(Glifo("\uE721", cel * 0.42), "Pesquisar", () => Janelas.Win(0x53)));
        if (D.BotaoTarefas) meio.Children.Add(Botao(Glifo("\uE7C4", cel * 0.42), "Visão de tarefas", () => Janelas.Win(0x09)));
        bool separou = meio.Children.Count == 0;
        foreach (var i in itens)
        {
            if (!separou) { meio.Children.Add(Divisor()); separou = true; }
            meio.Children.Add(Programa(i));
        }

        if (D.BotaoLixeira) meio.Children.Add(Botao(Glifo("\uE74D", cel * 0.42), "Lixeira", () => Abrir("shell:RecycleBinFolder")));

        var fim = new StackPanel { Orientation = dir };
        if (D.BotaoMusica)
        {
            fim.Children.Add(Botao(Glifo("\uE892", 13), "Música anterior", () => Musica(-1), cel * 0.65));
            fim.Children.Add(Botao(Glifo("\uE768", 15), "Tocar ou pausar", () => Musica(0), cel * 0.65));
            fim.Children.Add(Botao(Glifo("\uE893", 13), "Próxima música", () => Musica(1), cel * 0.65));
        }
        hora = data = som = bateria = null;
        if (D.Sistema)
        {
            fim.Children.Add(Botao(Glifo(Vertical ? "\uE76C" : "\uE70E", 11), "Ícones escondidos", AbrirOcultos, cel * 0.6));
            var s = new StackPanel { Orientation = dir };
            s.Children.Add(som = Glifo("", 14));
            s.Children.Add(bateria = new TextBlock { FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = Vertical ? new Thickness(0, 3, 0, 0) : new Thickness(6, 0, 0, 0) });
            var b = Botao(s, "Wi-Fi, som e bateria (a rodinha do mouse muda o volume)", () => Janelas.Win(0x41), double.NaN);
            b.MouseWheel += (_, e) => { if (Volume.Ler() is { } v) { Volume.Definir(v.nivel + (e.Delta > 0 ? 4 : -4)); if (v.mudo && e.Delta > 0) Volume.Mudo(false); volta = 0; } };
            fim.Children.Add(b);
        }
        if (D.Relogio)
        {
            var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            s.Children.Add(hora = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
            s.Children.Add(data = new TextBlock { FontSize = 10.5, Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
            if (cel < 32 || !D.Data) data.Visibility = Visibility.Collapsed;
            fim.Children.Add(Botao(s, "Notificações e calendário", () => Janelas.Win(0x4E), double.NaN));
        }

        if (D.BotaoMesa) fim.Children.Add(Botao(Glifo("\uE7F4", cel * 0.36), "Mostrar a área de trabalho", () => Janelas.Win(0x44), cel * 0.8));

        var tudo = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(fim, Vertical ? System.Windows.Controls.Dock.Bottom : System.Windows.Controls.Dock.Right);
        if (fim.Children.Count > 0) { fim.Children.Insert(0, Divisor()); tudo.Children.Add(fim); }
        tudo.Children.Add(meio);
        var al = !D.Inteira ? 1 : D.Lugar < 34 ? 0 : D.Lugar < 67 ? 1 : 2;
        if (Vertical) meio.VerticalAlignment = (VerticalAlignment)al; else meio.HorizontalAlignment = (HorizontalAlignment)al;

        caixa.Child = tudo;
        caixa.Padding = Vertical ? new Thickness(0, 12, 0, 12) : new Thickness(12, 0, 12, 0);
        double Raio(int pct) => Grossura / 2 * pct / 100;
        caixa.CornerRadius = D.CantosSeparados && D.Cantos?.Length == 4
            ? new CornerRadius(Raio(D.Cantos[0]), Raio(D.Cantos[1]), Raio(D.Cantos[2]), Raio(D.Cantos[3]))
            : new CornerRadius(Raio(D.Arredondar ?? 70));
        caixa.BorderThickness = new Thickness(D.ContornoPx);
        caixa.Width = Vertical ? Grossura : D.Inteira ? comprimento : double.NaN;
        caixa.Height = Vertical ? (D.Inteira ? comprimento : double.NaN) : Grossura;
        Textos(); // antes de medir: o texto faz parte do tamanho
        Pintar();
        Posicionar();
        if (!Coberta) Deslizar(recolhida && D.AutoOcultar, true);
        Animados();
    }

    // Esconde a janela inteira no mesmo instante, sem depender do próximo desenho
    void Cobrir(bool sim)
    {
        Coberta = sim;
        int v = sim ? 1 : 0;
        DwmSetWindowAttribute(hwnd, 13, ref v, 4);
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);

    void Posicionar()
    {
        if (desenho == null) return; // ainda não foi desenhada
        caixa.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double w = caixa.DesiredSize.Width, h = caixa.DesiredSize.Height;
        medida = new Size(w, h);
        double sobra = Vertical ? Height - h : Width - w;
        double p = D.Margem + Math.Max(0, sobra - 2 * D.Margem) * (D.Inteira ? 0 : D.Lugar / 100);
        px = D.Borda switch { "esquerda" => D.Margem, "direita" => Faixa - D.Margem - w, _ => p };
        py = D.Borda switch { "cima" => D.Margem, "baixo" => Faixa - D.Margem - h, _ => p };
        encolhe.CenterX = px + (D.Borda == "esquerda" ? 0 : D.Borda == "direita" ? w : w / 2);
        encolhe.CenterY = py + (D.Borda == "cima" ? 0 : D.Borda == "baixo" ? h : h / 2);
        foreach (var e in new[] { caixa, aura, luz }) { Canvas.SetLeft(e, px); Canvas.SetTop(e, py); }
        aura.Width = luz.Width = w; aura.Height = luz.Height = h;
        auraBase.CornerRadius = luz.CornerRadius = caixa.CornerRadius;
        Aura(w, h);
    }

    // ---------- efeitos ----------
    Color CorBrilho => Barra.LerCor(D.AuraCor.Length > 0 ? D.AuraCor : cfg.Destaque);

    void Aura(double w, double h)
    {
        if (D.Aura == "nenhuma" || w <= 0 || h <= 0) { aura.Visibility = Visibility.Collapsed; aura.Effect = auraBase.Effect = null; return; }
        bool neon = D.Aura == "neon";
        var cor = neon ? CorBrilho : Colors.Black;
        double forca = Math.Min(D.AuraForca, 100), extra = Math.Max(D.AuraForca - 100, 0) / 100.0;
        aura.Visibility = Visibility.Visible;
        auraBase.Background = new SolidColorBrush(cor);
        // O efeito do WPF escurece a cor (lê o valor linear como se fosse o comum). Assim ela sai igual à escolhida
        var luzCor = Color.FromScRgb(1, cor.R / 255f, cor.G / 255f, cor.B / 255f);
        auraBase.Effect = new DropShadowEffect { Color = luzCor, BlurRadius = 8 + forca * 0.32, ShadowDepth = neon ? 0 : 3, Direction = 270, Opacity = neon ? 1 : 0.35 + forca * 0.006 };
        // Acima de 100% uma segunda camada reforça a luz sem espalhar muito: a área acesa recebe os cliques da janela de trás
        aura.Effect = extra > 0 ? new DropShadowEffect { Color = luzCor, BlurRadius = 14, ShadowDepth = 0, Opacity = extra } : null;
        // Só o lado de fora aparece, para não manchar o fundo transparente
        aura.Clip = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(-60, -60, w + 120, h + 120)), Contorno(w, h, caixa.CornerRadius));
    }

    static Geometry Contorno(double w, double h, CornerRadius c)
    {
        var g = new StreamGeometry();
        using (var x = g.Open())
        {
            void Canto(double r, double ax, double ay) => x.ArcTo(new Point(ax, ay), new Size(r, r), 0, false, SweepDirection.Clockwise, true, false);
            x.BeginFigure(new Point(c.TopLeft, 0), true, true);
            x.LineTo(new Point(w - c.TopRight, 0), true, false); Canto(c.TopRight, w, c.TopRight);
            x.LineTo(new Point(w, h - c.BottomRight), true, false); Canto(c.BottomRight, w - c.BottomRight, h);
            x.LineTo(new Point(c.BottomLeft, h), true, false); Canto(c.BottomLeft, 0, h - c.BottomLeft);
            x.LineTo(new Point(0, c.TopLeft), true, false); Canto(c.TopLeft, c.TopLeft, 0);
        }
        g.Freeze();
        return g;
    }

    /// <summary>Liga os efeitos contínuos só enquanto a barra está à vista, para não gastar à toa.</summary>
    void Animados()
    {
        bool vista = !recolhida && grupo.Visibility == Visibility.Visible && !fechada;
        if (brilho.IsEnabled != (D.Luz && vista)) { if (brilho.IsEnabled) brilho.Stop(); else { brilho.Start(); PassarLuz(); } }
        bool gira = D.ContornoGira && D.ContornoPx > 0 && vista;
        if (gira == girando) return;
        girando = gira;
        if (!gira) { giro.BeginAnimation(RotateTransform.AngleProperty, null); return; }
        var a = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(5)) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(a, 15);
        giro.BeginAnimation(RotateTransform.AngleProperty, a);
    }

    void PassarLuz()
    {
        if (recolhida || !D.Luz) return;
        var t = new TranslateTransform(-1, 0);
        if (Vertical) t = new TranslateTransform(0, -1);
        luz.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0), EndPoint = Vertical ? new Point(0, 1) : new Point(1, 0), RelativeTransform = t,
            GradientStops = { new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.35), new GradientStop(Color.FromArgb(85, 255, 255, 255), 0.5), new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.65) }
        };
        luz.Visibility = Visibility.Visible;
        var a = new DoubleAnimation(-1, 1, TimeSpan.FromMilliseconds(1200)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
        Timeline.SetDesiredFrameRate(a, 30);
        a.Completed += (_, _) => luz.Visibility = Visibility.Collapsed;
        t.BeginAnimation(Vertical ? TranslateTransform.YProperty : TranslateTransform.XProperty, a);
    }

    static void Animar(IAnimatable o, DependencyProperty p, double ate, int ms, IEasingFunction e = null) =>
        o.BeginAnimation(p, new DoubleAnimation(ate, TimeSpan.FromMilliseconds(Math.Max(1, ms))) { EasingFunction = e ?? new CubicEase { EasingMode = EasingMode.EaseOut } });

    /// <summary>Aumenta os ícones conforme o mouse (null = mouse saiu).</summary>
    internal void Ampliar(Point? m)
    {
        if (!D.Zoom && m != null) return;
        double passo = cel + D.Espaco;
        foreach (var i in itens)
        {
            double z = 1;
            if (m is Point p && i.Botao.IsLoaded)
            {
                var c = i.Botao.TranslatePoint(new Point(i.Botao.ActualWidth / 2, i.Botao.ActualHeight / 2), caixa);
                double d = Math.Abs(Vertical ? p.Y - c.Y : p.X - c.X) / passo;
                double f = D.Onda ? (d < 2.5 ? (Math.Cos(d / 2.5 * Math.PI) + 1) / 2 : 0) : i.Botao.IsMouseOver ? 1 : 0;
                z = 1 + f * D.ZoomForca / 100;
            }
            if (Math.Abs(z - i.Zoom) < 0.015 && (z != 1 || i.Zoom == 1)) continue;
            i.Zoom = z;
            Animar(i.Escala, ScaleTransform.ScaleXProperty, z, 110); Animar(i.Escala, ScaleTransform.ScaleYProperty, z, 110);
        }
    }

    internal void EfeitoDoClique(Item i)
    {
        DoubleAnimationUsingKeyFrames Quadros(params (int ms, double v)[] q)
        {
            var a = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            foreach (var (ms, v) in q) a.KeyFrames.Add(new EasingDoubleKeyFrame(v, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms)), new SineEase { EasingMode = EasingMode.EaseInOut }));
            return a;
        }
        switch (D.Clique)
        {
            case "pular":
                double s = (D.Borda is "baixo" or "direita" ? -1 : 1) * cel * 0.45;
                i.Pulo.BeginAnimation(Vertical ? TranslateTransform.XProperty : TranslateTransform.YProperty, Quadros((0, 0), (150, s), (300, 0), (400, s * 0.4), (500, 0)));
                break;
            case "pulsar":
                var p = Quadros((0, 1), (110, 0.75), (260, 1.25), (380, 1));
                p.Completed += (_, _) => { i.Zoom = -1; if (!caixa.IsMouseOver) Ampliar(null); };
                i.Escala.BeginAnimation(ScaleTransform.ScaleXProperty, p); i.Escala.BeginAnimation(ScaleTransform.ScaleYProperty, p);
                break;
            case "girar":
                i.Giro.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(500)) { FillBehavior = FillBehavior.Stop, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
                break;
            case "confete": Confete(i); break;
        }
    }

    void Confete(Item i)
    {
        var c = i.Botao.TranslatePoint(new Point(i.Botao.ActualWidth / 2, i.Botao.ActualHeight / 2), this);
        double frente = D.Borda switch { "baixo" => -90, "cima" => 90, "esquerda" => 0, _ => 180 };
        var r = Random.Shared;
        for (int n = 0; n < 18; n++)
        {
            double ang = (frente + r.Next(-65, 66)) * Math.PI / 180, d = r.Next(50, 150);
            var mover = new TranslateTransform(c.X, c.Y);
            var e = new Rectangle { Width = 7, Height = 7, RadiusX = n % 2 * 4, RadiusY = n % 2 * 4, RenderTransform = mover, Fill = new SolidColorBrush(Barra.LerCor(new[] { "#F43F5E", "#FACC15", "#22C55E", "#38BDF8", "#A855F7", "#FB923C" }[n % 6])) };
            festa.Children.Add(e);
            Animar(mover, TranslateTransform.XProperty, c.X + Math.Cos(ang) * d, 750); Animar(mover, TranslateTransform.YProperty, c.Y + Math.Sin(ang) * d, 750);
            var some = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(800)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
            some.Completed += (_, _) => festa.Children.Remove(e);
            e.BeginAnimation(OpacityProperty, some);
        }
    }

    /// <summary>Arrastar um programa ou arquivo para a barra fixa ele.</summary>
    void Soltou(DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] l) FixarArquivos(l);
    }

    internal void FixarArquivos(string[] l)
    {
        foreach (var arq in l)
        {
            string alvo = arq;
            if (arq.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                try
                {
                    // Usa o programa de verdade, para a marca de "aberto" funcionar; com argumentos, mantém o atalho
                    dynamic a = ((dynamic)Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"))).CreateShortcut(arq);
                    string t = a.TargetPath, args = a.Arguments;
                    if (File.Exists(t) && string.IsNullOrEmpty(args)) alvo = t;
                }
                catch (Exception) { }
            if (D.Fixados.All(f => !f.Alvo.Equals(alvo, StringComparison.OrdinalIgnoreCase)))
                D.Fixados.Add(new Atalho { Nome = System.IO.Path.GetFileNameWithoutExtension(arq), Alvo = alvo });
        }
        Salvou();
    }

    // Miniaturas: aparecem depois de um instante com o mouse parado no ícone
    void VerPrevia()
    {
        if (!D.Previa || menu != null || arrastando || recolhida || Coberta) { sobre = clicado = null; previa.Esconder(); return; }
        var i = caixa.IsMouseOver ? itens.FirstOrDefault(x => x.Botao.IsMouseOver) : null;
        if (i != clicado) clicado = null; // depois do clique, só volta a mostrar quando o mouse sair do ícone
        Previas(i, previa.IsMouseOver, DateTime.Now);
    }

    internal void Previas(Item i, bool naMiniatura, DateTime agora)
    {
        if (i == null)
        {
            if (!previa.Aberta) { sobre = null; return; }
            // Dá tempo de levar o mouse do ícone até a miniatura
            if (naMiniatura) foraDesde = agora;
            else if ((agora - foraDesde).TotalMilliseconds > 400) { sobre = null; previa.Esconder(); }
            return;
        }
        foraDesde = agora;
        if (i == clicado) return;
        if (i != sobre)
        {
            sobre = i; sobreDesde = agora;
            if (!previa.Aberta) return;
            if (i.Abertas.Count > 0) MostrarPrevia(i); else previa.Esconder();
        }
        else if (!previa.Aberta && i.Abertas.Count > 0 && (agora - sobreDesde).TotalMilliseconds > 450) MostrarPrevia(i);
    }

    internal void MostrarPrevia(Item i)
    {
        var c = i.Botao.TranslatePoint(new Point(i.Botao.ActualWidth / 2, i.Botao.ActualHeight / 2), this);
        double vao = 10 + (D.Zoom ? cel * D.ZoomForca / 250 : 0);
        double x = Left + (D.Borda switch { "esquerda" => px + caixa.ActualWidth + vao, "direita" => px - vao, _ => c.X });
        double y = Top + (D.Borda switch { "cima" => py + caixa.ActualHeight + vao, "baixo" => py - vao, _ => c.Y });
        previa.Mostrar(i.Abertas, x, y, D.Borda);
    }

    void Pintar()
    {
        // Com 0% ainda sobra um fundo invisível, para dar para arrastar
        byte a = (byte)Math.Max(2, (barra.Normal ? 100 : D.Fundo) * 255 / 100);
        // Escurece a cor para o texto branco aparecer
        double f = D.CorViva ? 1 : 0.6;
        Color Fundo(Color c) => Color.FromArgb(a, (byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f));
        caixa.Background = barra.CorAtual is not Color cor ? new SolidColorBrush(D.TextoEscuro ? Color.FromArgb(a, 240, 240, 245) : Color.FromArgb(a, 24, 24, 30))
            : cfg.ModoCor == "degrade" ? new LinearGradientBrush(Fundo(cor), Fundo(Barra.LerCor(cfg.Cor2)), Vertical ? 90 : 0)
            : new SolidColorBrush(Fundo(cor));
        if (D.ContornoGira)
        {
            var arco = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1), RelativeTransform = giro };
            string[] cs = { "#F43F5E", "#FACC15", "#22C55E", "#38BDF8", "#A855F7", "#F43F5E" };
            for (int n = 0; n < cs.Length; n++) arco.GradientStops.Add(new GradientStop(Barra.LerCor(cs[n]), n / 5.0));
            caixa.BorderBrush = arco;
        }
        else if (D.ContornoBrilho && D.Aura == "neon") caixa.BorderBrush = new SolidColorBrush(CorBrilho);
        else caixa.BorderBrush = new SolidColorBrush(string.IsNullOrEmpty(D.ContornoCor) ? (D.TextoEscuro ? Color.FromArgb(45, 0, 0, 0) : Color.FromArgb(45, 255, 255, 255)) : Barra.LerCor(D.ContornoCor));
    }

    static TextBlock Glifo(string g, double t) => new()
    {
        Text = g, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = t,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };

    FrameworkElement Divisor() => new Rectangle
    {
        Fill = Foreground, Opacity = 0.2,
        Width = Vertical ? cel * 0.6 : 1, Height = Vertical ? 1 : cel * 0.6,
        Margin = Vertical ? new Thickness(0, 6, 0, 6) : new Thickness(6, 0, 6, 0)
    };

    Button Botao(FrameworkElement conteudo, string nome, Action clicar, double largura = 0)
    {
        if (largura == 0) largura = cel;
        double e = D.Espaco / 2.0;
        var b = new Button
        {
            Style = (Style)FindResource("NaBarra"), Foreground = Foreground, Content = conteudo, ToolTip = nome,
            Width = Vertical ? cel : largura, Height = Vertical ? largura : cel,
            Padding = double.IsNaN(largura) ? (Vertical ? new Thickness(0, 6, 0, 6) : new Thickness(8, 0, 8, 0)) : new Thickness(0),
            Margin = Vertical ? new Thickness(0, e, 0, e) : new Thickness(e, 0, e, 0)
        };
        AutomationProperties.SetName(b, nome);
        b.Click += (_, _) => clicar();
        return b;
    }

    Button Programa(Item i)
    {
        var img = Programas.Icone(i.Alvo);
        double t = cel * D.Icone / 100;
        FrameworkElement ic = img != null ? new Image { Source = img, Width = t, Height = t } : new TextBlock { Text = i.Nome.Length > 0 ? i.Nome[..1] : "?", FontSize = t * 0.7, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(ic, BitmapScalingMode.HighQuality);
        ic.VerticalAlignment = VerticalAlignment.Center;
        if (img != null && D.IconeCanto > 0) ic.Clip = new RectangleGeometry(new Rect(0, 0, t, t), t / 2 * D.IconeCanto / 100, t / 2 * D.IconeCanto / 100);
        i.Escala = new ScaleTransform(1, 1); i.Giro = new RotateTransform(); i.Pulo = new TranslateTransform();
        // O giro é em volta do meio; o crescimento sai da beirada da barra
        var dentro = new Grid { Width = t, Height = t, RenderTransform = i.Giro, RenderTransformOrigin = new Point(.5, .5), Children = { ic } };
        ic = new Grid { Width = t, Height = t, VerticalAlignment = VerticalAlignment.Center, Children = { dentro } };
        ic.RenderTransform = new TransformGroup { Children = { i.Escala, i.Pulo } };
        ic.RenderTransformOrigin = D.Borda switch { "cima" => new Point(.5, 0), "esquerda" => new Point(0, .5), "direita" => new Point(1, .5), _ => new Point(.5, 1) };
        i.Marca = new Border
        {
            CornerRadius = new CornerRadius(1.5), Width = 3, Height = 3, IsHitTestVisible = false,
            HorizontalAlignment = D.Borda switch { "esquerda" => HorizontalAlignment.Left, "direita" => HorizontalAlignment.Right, _ => HorizontalAlignment.Center },
            VerticalAlignment = D.Borda switch { "cima" => VerticalAlignment.Top, "baixo" => VerticalAlignment.Bottom, _ => VerticalAlignment.Center }
        };
        var g = new Grid { Width = cel, Height = cel };
        g.Children.Add(ic); g.Children.Add(i.Marca);
        var b = i.Botao = Botao(g, i.Nome, () => Clicou(i));
        b.MouseUp += (_, e) => { if (e.ChangedButton == MouseButton.Middle) Abrir(i.Alvo); };
        b.MouseRightButtonUp += (_, e) => { e.Handled = true; MenuDoItem(i); };
        return b;
    }

    // ---------- cliques ----------
    void Clicou(Item i)
    {
        previa.Esconder(); sobre = null; clicado = i;
        EfeitoDoClique(i);
        if (i.Abertas.Count == 0) Abrir(i.Alvo);
        else if (i.Abertas.Count == 1)
        {
            var h = i.Abertas[0].H;
            if (Barra.GetForegroundWindow() == h) Janelas.Minimizar(h); else Janelas.Focar(h);
        }
        else
        {
            var m = new ContextMenu();
            foreach (var j in i.Abertas) Op(m, j.Titulo, () => Janelas.Focar(j.H));
            MostrarMenu(m, i.Botao);
        }
    }

    void AbrirOcultos()
    {
        // Ponto encostado na barra, em pixels da tela, na altura da setinha
        var m = Mouse();
        var r = caixa.TransformToAncestor(this).TransformBounds(new Rect(caixa.RenderSize));
        double x = D.Borda switch { "esquerda" => Left + r.Right + 8, "direita" => Left + r.Left - 8, _ => Math.Clamp(m.X, Left + r.Left, Left + r.Right) };
        double y = D.Borda switch { "cima" => Top + r.Bottom + 8, "baixo" => Top + r.Top - 8, _ => Math.Clamp(m.Y, Top + r.Top, Top + r.Bottom) };
        var z = VisualTreeHelper.GetDpi(this);
        barra.AbrirOcultos((int)(x * z.DpiScaleX), (int)(y * z.DpiScaleY), D.Borda);
    }

    static void Abrir(string alvo)
    {
        try { Process.Start(new ProcessStartInfo(alvo) { UseShellExecute = true }); }
        catch (Exception) { System.Media.SystemSounds.Exclamation.Play(); }
    }

    static void Op(ContextMenu m, string texto, Action a)
    {
        if (texto.Length > 60) texto = texto[..57] + "...";
        var o = new MenuItem { Header = new TextBlock { Text = texto } };
        AutomationProperties.SetName(o, texto);
        o.Click += (_, _) => a();
        m.Items.Add(o);
    }

    void MenuDoItem(Item i)
    {
        var m = new ContextMenu();
        foreach (var j in i.Abertas) Op(m, j.Titulo, () => Janelas.Focar(j.H));
        if (i.Abertas.Count > 0) m.Items.Add(new Separator());
        Op(m, i.Abertas.Count > 0 ? "Abrir outra janela" : "Abrir " + i.Nome, () => Abrir(i.Alvo));
        if (i.Fixado == null) Op(m, "Fixar na barra", () => { if (D.Fixados.All(f => f.Alvo != i.Alvo)) D.Fixados.Add(new Atalho { Nome = i.Nome, Alvo = i.Alvo }); Salvou(); });
        else
        {
            int n = D.Fixados.IndexOf(i.Fixado);
            if (n > 0) Op(m, Vertical ? "Mover para cima" : "Mover para a esquerda", () => Mover(n, n - 1));
            if (n >= 0 && n < D.Fixados.Count - 1) Op(m, Vertical ? "Mover para baixo" : "Mover para a direita", () => Mover(n, n + 1));
            Op(m, "Desafixar da barra", () => { D.Fixados.Remove(i.Fixado); Salvou(); });
        }
        if (i.Abertas.Count > 0) Op(m, i.Abertas.Count > 1 ? "Fechar todas as janelas" : "Fechar janela", () => i.Abertas.ForEach(j => Janelas.Fechar(j.H)));
        MostrarMenu(m, i.Botao);
    }

    void Mover(int de, int para) { var x = D.Fixados[de]; D.Fixados.RemoveAt(de); D.Fixados.Insert(para, x); Salvou(); }
    void Salvou() { cfg.Salvar(); Montar(); }

    void MenuDaBarra()
    {
        var m = new ContextMenu();
        Op(m, "Personalizar a barra", () => (Application.Current as App)?.AbrirPainel());
        Op(m, "Mostrar a área de trabalho", () => Janelas.Win(0x44));
        Op(m, "Gerenciador de Tarefas", () => Abrir("taskmgr.exe"));
        m.Items.Add(new Separator());
        Op(m, "Voltar para a barra do Windows", () => Dispatcher.BeginInvoke(() => (Application.Current as App)?.LigarDock(false)));
        MostrarMenu(m, caixa);
    }

    void MostrarMenu(ContextMenu m, UIElement perto)
    {
        m.PlacementTarget = perto;
        m.Placement = D.Borda switch { "cima" => PlacementMode.Bottom, "esquerda" => PlacementMode.Right, "direita" => PlacementMode.Left, _ => PlacementMode.Top };
        m.Closed += (_, _) => { if (menu == m) menu = null; };
        previa.Esconder();
        menu = m;
        rapido.Interval = TimeSpan.FromMilliseconds(80);
        m.IsOpen = true;
    }

    public void Alternar() { pedidoEsconder = !pedidoEsconder; Atualizar(); }

    // ---------- ocultar e arrastar ----------
    void Vigiar()
    {
        // A barra não recebe foco, então o menu não fecha sozinho ao clicar fora
        if (menu != null && Janelas.Clicando && !menu.IsMouseOver) menu.IsOpen = false;
        if (Teste) return;
        // Só olha o mouse bem de perto quando precisa
        var ritmo = TimeSpan.FromMilliseconds(D.AutoOcultar || menu != null || previa.Aberta || caixa.IsMouseOver ? 80 : 250);
        if (rapido.Interval != ritmo) rapido.Interval = ritmo;
        VerPrevia();
        if (Coberta) return;
        if (!D.AutoOcultar) { if (recolhida) Deslizar(false); return; }
        if (arrastando || menu != null || previa.Aberta || grupo.Visibility != Visibility.Visible) return;
        var m = Mouse();
        double naBorda = D.Borda switch { "cima" => m.Y, "esquerda" => m.X, "direita" => SystemParameters.PrimaryScreenWidth - 1 - m.X, _ => SystemParameters.PrimaryScreenHeight - 1 - m.Y };
        double ao = Vertical ? m.Y : m.X, ini = Vertical ? py : px, tam = Vertical ? caixa.ActualHeight : caixa.ActualWidth;
        bool dentro = ao >= ini - 10 && ao <= ini + tam + 10 && naBorda >= -2 && naBorda <= (recolhida ? 2 : D.Margem + Grossura + 6);
        // Com o painel em uso a barra fica à mostra, para ver as mudanças na hora
        if (dentro || barra.OcultosAbertos || (Application.Current as App)?.PainelEmUso == true) { saiu = DateTime.MaxValue; if (recolhida) Deslizar(false); }
        else if (!recolhida)
        {
            if (saiu == DateTime.MaxValue) saiu = DateTime.Now;
            else if ((DateTime.Now - saiu).TotalMilliseconds > D.Demora) Deslizar(true);
        }
    }

    Point Mouse()
    {
        var p = System.Windows.Forms.Cursor.Position;
        var d = VisualTreeHelper.GetDpi(this);
        return new Point(p.X / d.DpiScaleX, p.Y / d.DpiScaleY);
    }

    internal void Deslizar(bool esconder, bool jaFoi = false)
    {
        bool apareceu = recolhida && !esconder;
        recolhida = esconder;
        if (apareceu) Atualizar();
        saiu = DateTime.MaxValue;
        double f = esconder && D.Entrada == "deslizar" ? D.Margem + Grossura + 4 + (D.Aura == "nenhuma" ? 0 : 45) : 0;
        double x = D.Borda == "esquerda" ? -f : D.Borda == "direita" ? f : 0, y = D.Borda == "cima" ? -f : D.Borda == "baixo" ? f : 0;
        int ms = jaFoi ? 1 : D.Velocidade;
        double tam = esconder && D.Entrada == "crescer" ? 0.05 : 1;
        Animar(desliza, TranslateTransform.XProperty, x, ms); Animar(desliza, TranslateTransform.YProperty, y, ms);
        Animar(encolhe, ScaleTransform.ScaleXProperty, tam, ms); Animar(encolhe, ScaleTransform.ScaleYProperty, tam, ms);
        Animar(grupo, OpacityProperty, esconder && D.Entrada != "deslizar" ? 0 : 1, ms);
        Animados();
    }

    void Arrastar()
    {
        var m = Mouse();
        if (!mudou && (m - inicio).Length < 6) return; // só um clique, não um arrasto
        double w = SystemParameters.PrimaryScreenWidth, h = SystemParameters.PrimaryScreenHeight;
        var perto = new[] { ("cima", m.Y), ("baixo", h - m.Y), ("esquerda", m.X), ("direita", w - m.X) }.MinBy(x => x.Item2);
        // Só troca de lado quando chega perto da outra borda
        if (perto.Item1 != D.Borda && perto.Item2 < 90) { D.Borda = perto.Item1; mudou = true; pega = 0; Desenhar(); Atualizar(); return; }
        if (D.Inteira) return;
        double total = Vertical ? h : w, tam = Vertical ? caixa.ActualHeight : caixa.ActualWidth, sobra = total - tam - 2 * D.Margem;
        if (sobra <= 0) return;
        double l = Math.Clamp(((Vertical ? m.Y : m.X) - pega - tam / 2 - D.Margem) / sobra * 100, 0, 100);
        foreach (var ima in new[] { 0.0, 50, 100 }) if (Math.Abs(l - ima) < 3) l = ima;
        if (Math.Abs(l - D.Lugar) < 0.2) return;
        D.Lugar = l; mudou = true;
        Posicionar();
    }

    // ---------- espaço reservado ----------
    void Reservar() { reserva.Stop(); reserva.Start(); }
    void ReservarAgora()
    {
        if (Teste) return;
        int b = D.Borda switch { "esquerda" => 0, "cima" => 1, "direita" => 2, _ => 3 };
        double z = Vertical ? VisualTreeHelper.GetDpi(this).DpiScaleX : VisualTreeHelper.GetDpi(this).DpiScaleY;
        var novo = (b, D.AutoOcultar ? 0 : (int)Math.Ceiling((Grossura + D.Margem) * z));
        if (novo == reservado) return; // repetir faria as janelas maximizadas piscarem
        reservado = novo;
        Barra.Reservar(hwnd, novo.Item1, novo.Item2);
    }
}
