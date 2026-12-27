using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BarIsland;

/// <summary>Janela de escolher cor. Avisa a cada mudança, para a barra mudar ao vivo.</summary>
public class EscolherCor : Window
{
    const double L = 336, A = 190;
    static readonly string[] Prontas = { "#EF4444", "#F97316", "#F59E0B", "#EAB308", "#84CC16", "#22C55E", "#14B8A6", "#06B6D4", "#3B82F6",
                                         "#6366F1", "#8B5CF6", "#A855F7", "#D946EF", "#EC4899", "#78716C", "#64748B", "#111827", "#FFFFFF" };
    readonly Action<string> aoMudar;
    readonly DispatcherTimer avisa = new() { Interval = TimeSpan.FromMilliseconds(80) };
    readonly SolidColorBrush matizPura = new(), nova = new();
    readonly Ellipse alvo = Anel(18), alvoMatiz = Anel(20);
    readonly TextBox hex = new() { Width = 104, MaxLength = 7, VerticalAlignment = VerticalAlignment.Center };
    double h, s, v; // matiz 0-360, saturação e brilho 0-1
    bool escrevendo;

    public string Cor { get; private set; }

    public EscolherCor(string atual, IEnumerable<string> recentes, Action<string> mudou)
    {
        aoMudar = mudou;
        Title = "Escolher cor";
        App.Legivel(this);
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight; ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Pincel("#17171C"); Foreground = Brushes.White; FontFamily = new FontFamily("Segoe UI"); FontSize = 14;
        SourceInitialized += (_, _) => { int redondo = 2; DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref redondo, 4); };
        avisa.Tick += (_, _) => { avisa.Stop(); aoMudar(Cor); };
        Closed += (_, _) => avisa.Stop();

        var p = new StackPanel { Margin = new Thickness(20, 14, 20, 20), Width = L };
        Content = new Border { BorderBrush = Pincel("#33333D"), BorderThickness = new Thickness(1), Child = p };

        var topo = new DockPanel { Background = Brushes.Transparent, Margin = new Thickness(0, 0, 0, 12) };
        topo.MouseLeftButtonDown += (_, _) => DragMove();
        var fechar = new Button { Content = "✕", Background = Brushes.Transparent, Padding = new Thickness(9, 4, 9, 4), IsCancel = true, ToolTip = "Cancelar" };
        AutomationProperties.SetName(fechar, "Fechar");
        DockPanel.SetDock(fechar, System.Windows.Controls.Dock.Right);
        topo.Children.Add(fechar);
        topo.Children.Add(new TextBlock { Text = "Escolha a cor", FontSize = 18, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        p.Children.Add(topo);

        // Quadro: para a direita fica mais viva, para baixo mais escura
        Border Camada(Brush b) => new() { CornerRadius = new CornerRadius(12), Background = b, IsHitTestVisible = false };
        var quadro = new Grid { Width = L, Height = A, Background = Brushes.Transparent, Cursor = Cursors.Cross };
        quadro.Children.Add(Camada(matizPura));
        quadro.Children.Add(Camada(new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0)));
        quadro.Children.Add(Camada(new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90)));
        quadro.Children.Add(new Canvas { Children = { alvo } });
        Arrastavel(quadro, q => { s = Math.Clamp(q.X / L, 0, 1); v = 1 - Math.Clamp(q.Y / A, 0, 1); Mudou(); });
        p.Children.Add(quadro);

        var arco = new LinearGradientBrush { EndPoint = new Point(1, 0) };
        for (int i = 0; i <= 6; i++) arco.GradientStops.Add(new GradientStop(DeHsv(i * 60 % 360, 1, 1), i / 6.0));
        var matiz = new Grid { Width = L, Height = 22, Margin = new Thickness(0, 12, 0, 14), Background = Brushes.Transparent, Cursor = Cursors.Hand };
        matiz.Children.Add(new Border { Height = 14, CornerRadius = new CornerRadius(7), Background = arco });
        matiz.Children.Add(new Canvas { Children = { alvoMatiz } });
        Arrastavel(matiz, q => { h = Math.Clamp(q.X / L, 0, 1) * 359.9; Mudou(); });
        p.Children.Add(matiz);

        var linha = new DockPanel();
        var antes = new Border { Width = 46, Height = 38, CornerRadius = new CornerRadius(10, 0, 0, 10), Background = Pincel(atual), Cursor = Cursors.Hand, ToolTip = "Cor de antes. Clique para voltar a ela" };
        antes.MouseLeftButtonUp += (_, _) => Usar(atual);
        linha.Children.Add(antes);
        linha.Children.Add(new Border { Width = 46, Height = 38, CornerRadius = new CornerRadius(0, 10, 10, 0), Background = nova, Margin = new Thickness(0, 0, 12, 0), ToolTip = "Cor nova" });
        AutomationProperties.SetName(hex, "Código da cor");
        hex.ToolTip = "Código da cor, por exemplo #7C3AED";
        hex.TextChanged += (_, _) => { if (!escrevendo && Codigo(hex.Text) is string c) Usar(c, false); };
        linha.Children.Add(hex);
        var gotas = new Button { Margin = new Thickness(12, 0, 0, 0), ToolTip = "Pegar uma cor da tela", Content = new StackPanel { Orientation = Orientation.Horizontal, Children = {
            new TextBlock { Text = "\uEF3C", FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }, new TextBlock { Text = "Da tela" } } } };
        AutomationProperties.SetName(gotas, "Pegar uma cor da tela");
        gotas.Click += async (_, _) => await ContaGotas();
        linha.Children.Add(gotas);
        p.Children.Add(linha);

        Amostras(p, "Prontas", Prontas);
        Amostras(p, "Usadas antes", recentes);

        var fim = new Grid { Margin = new Thickness(0, 18, 0, 0) };
        fim.ColumnDefinitions.Add(new ColumnDefinition()); fim.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) });
        var nao = new Button { Content = "Cancelar", IsCancel = true, Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 0, 8, 0) };
        var sim = new Button { Content = "Usar esta cor", IsDefault = true, Padding = new Thickness(12, 9, 12, 9), FontWeight = FontWeights.SemiBold };
        sim.SetResourceReference(BackgroundProperty, "Destaque");
        sim.Click += (_, _) => DialogResult = true;
        Grid.SetColumn(sim, 1);
        fim.Children.Add(nao); fim.Children.Add(sim);
        p.Children.Add(fim);

        Cor = Codigo(atual) ?? "#7C3AED";
        LerHsv(Barra.LerCor(Cor));
        Mostrar(true);
    }

    void Amostras(Panel p, string titulo, IEnumerable<string> cores)
    {
        var w = new WrapPanel { Margin = new Thickness(0, 6, -10, -6) };
        foreach (var c in cores)
        {
            var b = new Button { Width = 28, Height = 28, Margin = new Thickness(0, 0, 10.4, 8), ToolTip = c, Cursor = Cursors.Hand, Template = Redondo(), Background = Pincel(c) };
            AutomationProperties.SetName(b, c);
            b.Click += (_, _) => Usar(c);
            w.Children.Add(b);
        }
        if (w.Children.Count == 0) return;
        p.Children.Add(new TextBlock { Text = titulo, FontSize = 12, Foreground = (Brush)FindResource("Suave"), Margin = new Thickness(0, 14, 0, 0) });
        p.Children.Add(w);
    }

    static ControlTemplate Redondo()
    {
        var f = new FrameworkElementFactory(typeof(Border), "b");
        f.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
        f.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        f.SetValue(Border.BorderBrushProperty, new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)));
        f.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        var t = new ControlTemplate(typeof(Button)) { VisualTree = f };
        foreach (var prop in new[] { IsMouseOverProperty, IsKeyboardFocusedProperty })
            t.Triggers.Add(new Trigger { Property = prop, Value = true, Setters = { new Setter(Border.BorderBrushProperty, Brushes.White, "b"), new Setter(Border.BorderThicknessProperty, new Thickness(2), "b") } });
        return t;
    }

    static Ellipse Anel(double t) => new() { Width = t, Height = t, Stroke = Brushes.White, StrokeThickness = 3, IsHitTestVisible = false,
        Effect = new DropShadowEffect { BlurRadius = 4, ShadowDepth = 0, Opacity = 0.6 } };

    static void Arrastavel(FrameworkElement e, Action<Point> mover)
    {
        e.MouseLeftButtonDown += (_, m) => { e.CaptureMouse(); mover(m.GetPosition(e)); m.Handled = true; };
        e.MouseMove += (_, m) => { if (e.IsMouseCaptured) mover(m.GetPosition(e)); };
        e.MouseLeftButtonUp += (_, _) => e.ReleaseMouseCapture();
    }

    // ---------- cor ----------
    internal void Usar(string c, bool escrever = true)
    {
        LerHsv(Barra.LerCor(c));
        Cor = c;
        Mostrar(escrever);
        avisa.Start();
    }

    internal void Por(double matiz, double sat, double brilho) { h = matiz; s = sat; v = brilho; Mudou(); }

    void Mudou()
    {
        var c = DeHsv(h, s, v);
        Cor = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
        Mostrar(true);
        avisa.Start(); // junta as mudanças: no máximo uma a cada 80 ms
    }

    void Mostrar(bool escrever)
    {
        matizPura.Color = DeHsv(h, 1, 1);
        nova.Color = Barra.LerCor(Cor);
        alvo.Fill = nova; alvoMatiz.Fill = matizPura;
        Canvas.SetLeft(alvo, s * L - 9); Canvas.SetTop(alvo, (1 - v) * A - 9);
        Canvas.SetLeft(alvoMatiz, Math.Clamp(h / 360 * L - 10, -2, L - 18)); Canvas.SetTop(alvoMatiz, 1);
        if (!escrever) return;
        escrevendo = true; hex.Text = Cor; escrevendo = false;
    }

    /// <summary>Aceita #RGB e #RRGGBB, com ou sem o #. Devolve null se não for uma cor.</summary>
    internal static string Codigo(string t)
    {
        t = (t ?? "").Trim().TrimStart('#');
        if (t.Length == 3) t = $"{t[0]}{t[0]}{t[1]}{t[1]}{t[2]}{t[2]}";
        if (t.Length != 6) return null;
        foreach (var c in t) if (!Uri.IsHexDigit(c)) return null;
        return "#" + t.ToUpperInvariant();
    }

    void LerHsv(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, mx = Math.Max(r, Math.Max(g, b)), d = mx - Math.Min(r, Math.Min(g, b));
        // Cinza não tem matiz e preto não tem saturação: mantém os de antes, para as bolinhas não pularem
        if (d > 0) h = 60 * (mx == r ? ((g - b) / d + 6) % 6 : mx == g ? (b - r) / d + 2 : (r - g) / d + 4);
        if (mx > 0) s = d / mx;
        v = mx;
    }

    static Color DeHsv(double h, double s, double v)
    {
        byte F(double n) { double k = (n + h / 60) % 6; return (byte)Math.Round(255 * (v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)))); }
        return Color.FromRgb(F(5), F(3), F(1));
    }

    static SolidColorBrush Pincel(string c) => new(Barra.LerCor(c));

    // ---------- conta-gotas ----------
    async Task ContaGotas()
    {
        Opacity = 0; // sai da frente
        await Task.Delay(180);
        try
        {
            // Fotografa a tela só na memória e deixa a pessoa clicar na foto
            int w = (int)SystemParameters.PrimaryScreenWidth, a = (int)SystemParameters.PrimaryScreenHeight;
            var z = VisualTreeHelper.GetDpi(this);
            using var bmp = new System.Drawing.Bitmap((int)Math.Round(SystemParameters.PrimaryScreenWidth * z.DpiScaleX), (int)Math.Round(SystemParameters.PrimaryScreenHeight * z.DpiScaleY));
            using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(0, 0, 0, 0, bmp.Size);
            IntPtr hb = bmp.GetHbitmap();
            BitmapSource foto;
            try { foto = Imaging.CreateBitmapSourceFromHBitmap(hb, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); } finally { DeleteObject(hb); }

            var cor = new SolidColorBrush();
            var texto = new TextBlock { Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 4, 0) };
            var lupa = new Border { Background = Pincel("#17171C"), BorderBrush = Pincel("#3A3A45"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(8), Visibility = Visibility.Hidden,
                Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(8), Background = cor, BorderBrush = Brushes.White, BorderThickness = new Thickness(1) }, texto } } };
            var tela = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, Owner = this, Left = 0, Top = 0, Width = SystemParameters.PrimaryScreenWidth, Height = SystemParameters.PrimaryScreenHeight,
                Cursor = Cursors.Cross, Title = "Clique na cor", FontFamily = FontFamily, Content = new Grid { Children = { new Image { Source = foto, Stretch = Stretch.Fill }, new Canvas { Children = { lupa } } } } };
            string achada = null;
            string Ler(Point q)
            {
                var c = bmp.GetPixel(Math.Clamp((int)(q.X * z.DpiScaleX), 0, bmp.Width - 1), Math.Clamp((int)(q.Y * z.DpiScaleY), 0, bmp.Height - 1));
                return $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            }
            tela.MouseMove += (_, m) =>
            {
                var q = m.GetPosition(tela);
                texto.Text = Ler(q); cor.Color = Barra.LerCor(texto.Text); lupa.Visibility = Visibility.Visible;
                Canvas.SetLeft(lupa, q.X + 150 > w ? q.X - 150 : q.X + 20); Canvas.SetTop(lupa, q.Y + 80 > a ? q.Y - 70 : q.Y + 20);
            };
            tela.MouseLeftButtonDown += (_, m) => { achada = Ler(m.GetPosition(tela)); tela.Close(); };
            tela.MouseRightButtonDown += (_, _) => tela.Close();
            tela.KeyDown += (_, k) => { if (k.Key == Key.Escape) tela.Close(); };
            tela.ShowDialog();
            if (achada != null) Usar(achada);
        }
        catch (Exception x) when (x is System.ComponentModel.Win32Exception or ExternalException or ArgumentException) { }
        finally { Opacity = 1; Activate(); }
    }

    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
}
