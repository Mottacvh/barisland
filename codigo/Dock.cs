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
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MinhaBarra;

/// <summary>A barra nova. A janela ocupa a borda inteira da tela, mas as partes transparentes deixam o clique passar.</summary>
public class Dock : Window
{
    class Item
    {
        public string Nome, Alvo;
        public Atalho Fixado;
        public List<Janela> Abertas = new();
        public Button Botao;
        public Border Marca;
        public (bool, double) Estado = (false, -1); // último desenho da marca
    }

    readonly Config cfg;
    readonly Barra barra;
    readonly DispatcherTimer lento = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly DispatcherTimer rapido = new() { Interval = TimeSpan.FromMilliseconds(70) };
    readonly DispatcherTimer reserva = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly Border caixa = new() { SnapsToDevicePixels = true };
    readonly TranslateTransform desliza = new();
    List<Item> itens = new();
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
        caixa.RenderTransform = desliza;
        Content = new Grid { Children = { caixa } };
        caixa.SizeChanged += (_, _) => Posicionar();
        caixa.MouseLeftButtonDown += (_, _) => { 
            inicio = Mouse();
            pega = Vertical ? inicio.Y - caixa.Margin.Top - caixa.ActualHeight / 2 : inicio.X - caixa.Margin.Left - caixa.ActualWidth / 2;
            arrastando = true; mudou = false; caixa.CaptureMouse(); caixa.Cursor = Cursors.SizeAll;
        };
        caixa.MouseMove += (_, _) => { if (arrastando) Arrastar(); };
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
            lento.Stop(); rapido.Stop(); reserva.Stop();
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
        if (caixa.Visibility != vis) caixa.Visibility = vis;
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
        if (d == desenho)
            for (int i = 0; i < novos.Count; i++) { itens[i].Abertas = novos[i].Abertas; itens[i].Nome = novos[i].Nome; }
        else { itens = novos; desenho = d; Desenhar(); }

        var frente = Barra.GetForegroundWindow();
        foreach (var i in itens)
        {
            i.Botao.ToolTip = i.Abertas.Count == 1 ? i.Abertas[0].Titulo : i.Nome;
            bool ativa = i.Abertas.Any(j => j.H == frente);
            i.Marca.Visibility = i.Abertas.Count > 0 && D.Marca != "nenhuma" ? Visibility.Visible : Visibility.Hidden;
            double t = D.Marca == "linha" ? cel * (ativa ? 0.8 : 0.45) : ativa ? 16 : i.Abertas.Count > 1 ? 10 : 5;
            if (i.Estado == (ativa, t)) continue;
            i.Estado = (ativa, t);
            if (Vertical) i.Marca.Height = t; else i.Marca.Width = t;
            if (ativa) i.Marca.SetResourceReference(Border.BackgroundProperty, "Destaque"); else i.Marca.Background = Brushes.Silver;
        }

        if (hora != null) { hora.Text = DateTime.Now.ToString(D.Segundos ? "HH:mm:ss" : "HH:mm"); data.Text = DateTime.Now.ToString("dd/MM"); }
        if (som != null && (som.Text == "" || volta++ % 3 == 0))
        {
            var v = Volume.Ler();
            som.Text = v == null || v.Value.mudo ? "\uE74F" : "\uE767";
            var p = System.Windows.Forms.SystemInformation.PowerStatus;
            bateria.Text = p.BatteryLifePercent <= 1 ? $"{p.BatteryLifePercent * 100:0}%" : "";
        }
        if (!some && !Teste && menu == null) Barra.SetWindowPos(hwnd, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
    }

    void Desenhar()
    {
        double tw = SystemParameters.PrimaryScreenWidth, th = SystemParameters.PrimaryScreenHeight;
        double comprimento = (Vertical ? th : tw) - 2 * D.Margem;
        // Se não couber tudo, diminui os ícones em vez de cortar
        int qtd = itens.Count + (D.Iniciar ? 1 : 0) + (D.Pesquisa ? 1 : 0);
        double extra = Vertical ? 150 : 210;
        cel = Math.Clamp((comprimento - extra) / Math.Max(1, qtd) - D.Espaco, 20, D.Tamanho);

        double faixa = D.Margem + Grossura + (D.Zoom ? cel * D.ZoomForca / 100 : 0) + 4;
        Width = Vertical ? faixa : tw; Height = Vertical ? th : faixa;
        Left = D.Borda == "direita" ? tw - faixa : 0;
        Top = D.Borda == "baixo" ? th - faixa : 0;

        var dir = Vertical ? Orientation.Vertical : Orientation.Horizontal;
        var meio = new StackPanel { Orientation = dir };
        if (D.Iniciar)
        {
            var g = new UniformGrid { Rows = 2, Columns = 2, Width = cel * 0.5, Height = cel * 0.5 };
            for (int i = 0; i < 4; i++)
            {
                var q = new Border { CornerRadius = new CornerRadius(cel * 0.05), Margin = new Thickness(cel * 0.02) };
                q.SetResourceReference(Border.BackgroundProperty, "Destaque");
                g.Children.Add(q);
            }
            meio.Children.Add(Botao(g, "Iniciar", () => Janelas.Win(0)));
        }
        if (D.Pesquisa) meio.Children.Add(Botao(Glifo("\uE721", cel * 0.42), "Pesquisar", () => Janelas.Win(0x53)));
        bool separou = !D.Iniciar && !D.Pesquisa;
        foreach (var i in itens)
        {
            if (!separou) { meio.Children.Add(Divisor()); separou = true; }
            meio.Children.Add(Programa(i));
        }

        var fim = new StackPanel { Orientation = dir };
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
        caixa.HorizontalAlignment = D.Borda == "direita" ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        caixa.VerticalAlignment = D.Borda == "baixo" ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        Pintar();
        Posicionar();
        Deslizar(recolhida && D.AutoOcultar, true);
    }

    void Posicionar()
    {
        if (desenho == null) return; // ainda não foi desenhada
        double sobra = Vertical ? Height - caixa.ActualHeight : Width - caixa.ActualWidth;
        double p = D.Margem + Math.Max(0, sobra - 2 * D.Margem) * (D.Inteira ? 0 : D.Lugar / 100);
        caixa.Margin = D.Borda switch
        {
            "cima" => new Thickness(p, D.Margem, 0, 0),
            "esquerda" => new Thickness(D.Margem, p, 0, 0),
            "direita" => new Thickness(0, p, D.Margem, 0),
            _ => new Thickness(p, 0, 0, D.Margem)
        };
    }

    void Pintar()
    {
        // Com 0% ainda sobra um fundo invisível, para dar para arrastar
        byte a = (byte)Math.Max(2, (barra.Normal ? 100 : D.Fundo) * 255 / 100);
        // Escurece a cor para o texto branco aparecer
        Color Fundo(Color c) => Color.FromArgb(a, (byte)(c.R * 0.6), (byte)(c.G * 0.6), (byte)(c.B * 0.6));
        caixa.Background = barra.CorAtual is not Color cor ? new SolidColorBrush(Color.FromArgb(a, 24, 24, 30))
            : cfg.ModoCor == "degrade" ? new LinearGradientBrush(Fundo(cor), Fundo(Barra.LerCor(cfg.Cor2)), Vertical ? 90 : 0)
            : new SolidColorBrush(Fundo(cor));
        caixa.BorderBrush = new SolidColorBrush(string.IsNullOrEmpty(D.ContornoCor) ? Color.FromArgb(45, 255, 255, 255) : Barra.LerCor(D.ContornoCor));
    }

    static TextBlock Glifo(string g, double t) => new()
    {
        Text = g, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = t,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };

    FrameworkElement Divisor() => new Rectangle
    {
        Fill = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
        Width = Vertical ? cel * 0.6 : 1, Height = Vertical ? 1 : cel * 0.6,
        Margin = Vertical ? new Thickness(0, 6, 0, 6) : new Thickness(6, 0, 6, 0)
    };

    Button Botao(FrameworkElement conteudo, string nome, Action clicar, double largura = 0)
    {
        if (largura == 0) largura = cel;
        double e = D.Espaco / 2.0;
        var b = new Button
        {
            Style = (Style)FindResource("NaBarra"), Content = conteudo, ToolTip = nome,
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
        var escala = new ScaleTransform(1, 1);
        ic.RenderTransform = escala;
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
        b.MouseEnter += (_, _) => { if (D.Zoom) Zoom(1 + D.ZoomForca / 100.0); };
        b.MouseLeave += (_, _) => Zoom(1);
        void Zoom(double z)
        {
            var a = new DoubleAnimation(z, TimeSpan.FromMilliseconds(130)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            escala.BeginAnimation(ScaleTransform.ScaleXProperty, a); escala.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        b.MouseUp += (_, e) => { if (e.ChangedButton == MouseButton.Middle) Abrir(i.Alvo); };
        b.MouseRightButtonUp += (_, e) => { e.Handled = true; MenuDoItem(i); };
        return b;
    }

    // ---------- cliques ----------
    void Clicou(Item i)
    {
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
        var ritmo = TimeSpan.FromMilliseconds(D.AutoOcultar || menu != null ? 80 : 250);
        if (rapido.Interval != ritmo) rapido.Interval = ritmo;
        if (!D.AutoOcultar) { if (recolhida) Deslizar(false); return; }
        if (arrastando || menu != null || caixa.Visibility != Visibility.Visible) return;
        var m = Mouse();
        double naBorda = D.Borda switch { "cima" => m.Y, "esquerda" => m.X, "direita" => SystemParameters.PrimaryScreenWidth - 1 - m.X, _ => SystemParameters.PrimaryScreenHeight - 1 - m.Y };
        double ao = Vertical ? m.Y : m.X, ini = Vertical ? caixa.Margin.Top : caixa.Margin.Left, tam = Vertical ? caixa.ActualHeight : caixa.ActualWidth;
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

    void Deslizar(bool esconder, bool jaFoi = false)
    {
        bool apareceu = recolhida && !esconder;
        recolhida = esconder;
        if (apareceu) Atualizar();
        saiu = DateTime.MaxValue;
        double f = esconder ? D.Margem + Grossura + 4 : 0;
        double x = D.Borda == "esquerda" ? -f : D.Borda == "direita" ? f : 0, y = D.Borda == "cima" ? -f : D.Borda == "baixo" ? f : 0;
        var t = TimeSpan.FromMilliseconds(jaFoi ? 1 : 200);
        var e = new CubicEase { EasingMode = EasingMode.EaseOut };
        desliza.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(x, t) { EasingFunction = e });
        desliza.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(y, t) { EasingFunction = e });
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
