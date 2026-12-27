using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace MinhaBarra;

/// <summary>Miniaturas ao vivo das janelas de um programa, desenhadas pelo próprio Windows.</summary>
public class Previa : Window
{
    const double L = 210, A = 122, Topo = 34, Borda = 10;
    readonly List<IntPtr> minis = new();
    IntPtr hwnd;
    public bool Aberta { get; private set; }

    public Previa()
    {
        Title = "Miniaturas";
        WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        Background = new SolidColorBrush(Color.FromRgb(28, 28, 34)); Foreground = Brushes.White; FontFamily = new FontFamily("Segoe UI"); FontSize = 12;
        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            Barra.SetWindowLong(hwnd, -20, Barra.GetWindowLong(hwnd, -20) | 0x80 | 0x08000000);
            int redondo = 2;
            DwmSetWindowAttribute(hwnd, 33, ref redondo, 4);
            HwndSource.FromHwnd(hwnd).AddHook((IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) =>
            {
                if (m != 0x21) return IntPtr.Zero;
                ok = true;
                return (IntPtr)3;
            });
        };
    }

    /// <summary>Mostra as janelas; (x, y) é o ponto da barra em que ela encosta.</summary>
    public void Mostrar(List<Janela> janelas, double x, double y, string borda)
    {
        Soltar();
        double tw = SystemParameters.PrimaryScreenWidth, th = SystemParameters.PrimaryScreenHeight;
        bool deitada = borda is "cima" or "baixo";
        int cabe = Math.Max(1, (int)(((deitada ? tw : th) - 40) / (deitada ? L + Borda : A + Topo + Borda)));
        janelas = janelas.Take(Math.Min(cabe, 6)).ToList();
        var p = new StackPanel { Orientation = deitada ? Orientation.Horizontal : Orientation.Vertical, Margin = new Thickness(Borda / 2) };
        foreach (var j in janelas)
        {
            var d = new DockPanel { Width = L, Height = A + Topo, Margin = new Thickness(Borda / 2), Background = Brushes.Transparent, LastChildFill = true };
            var topo = new DockPanel { Height = Topo };
            DockPanel.SetDock(topo, System.Windows.Controls.Dock.Top);
            var fechar = new Button { Content = "✕", Style = (Style)FindResource("NaBarra"), Width = 26, Height = 26, ToolTip = "Fechar janela" };
            AutomationProperties.SetName(fechar, "Fechar " + j.Titulo);
            fechar.Click += (_, _) => { Janelas.Fechar(j.H); Esconder(); };
            DockPanel.SetDock(fechar, System.Windows.Controls.Dock.Right);
            topo.Children.Add(fechar);
            topo.Children.Add(new TextBlock { Text = j.Titulo, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 4, 0) });
            d.Children.Add(topo);
            d.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(18, 18, 22)), CornerRadius = new CornerRadius(4) });
            d.MouseLeftButtonUp += (_, _) => { Janelas.Focar(j.H); Esconder(); };
            d.MouseEnter += (_, _) => d.Background = new SolidColorBrush(Color.FromRgb(48, 48, 58));
            d.MouseLeave += (_, _) => d.Background = Brushes.Transparent;
            p.Children.Add(d);
        }
        Content = p;
        double w = Borda + (deitada ? janelas.Count : 1) * (L + Borda), a = Borda + (deitada ? 1 : janelas.Count) * (A + Topo + Borda);
        Width = w; Height = a;
        Left = Math.Clamp(borda switch { "esquerda" => x, "direita" => x - w, _ => x - w / 2 }, 4, Math.Max(4, tw - w - 4));
        Top = Math.Clamp(borda switch { "cima" => y, "baixo" => y - a, _ => y - a / 2 }, 4, Math.Max(4, th - a - 4));
        Show();
        Barra.SetWindowPos(hwnd, (IntPtr)(-1), 0, 0, 0, 0, 0x13);
        double z = VisualTreeHelper.GetDpi(this).DpiScaleX;
        for (int i = 0; i < janelas.Count; i++)
        {
            if (DwmRegisterThumbnail(hwnd, janelas[i].H, out var t) != 0) continue;
            minis.Add(t);
            DwmQueryThumbnailSourceSize(t, out var s);
            if (s.x <= 0 || s.y <= 0) continue;
            double e = Math.Min(L / s.x, A / s.y), mw = s.x * e, ma = s.y * e;
            double ox = Borda + (deitada ? i * (L + Borda) : 0) + (L - mw) / 2, oy = Borda + Topo + (deitada ? 0 : i * (A + Topo + Borda)) + (A - ma) / 2;
            var pr = new PROPS { flags = 1 | 8, destino = new RECT { l = (int)(ox * z), t = (int)(oy * z), r = (int)((ox + mw) * z), b = (int)((oy + ma) * z) }, visivel = 1 };
            DwmUpdateThumbnailProperties(t, ref pr);
        }
        Aberta = true;
    }

    public void Esconder()
    {
        if (!Aberta) return;
        Aberta = false;
        Soltar();
        Hide();
    }

    void Soltar() { foreach (var t in minis) DwmUnregisterThumbnail(t); minis.Clear(); }

    protected override void OnClosed(EventArgs e) { Soltar(); base.OnClosed(e); }

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] struct TAM { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct PROPS { public int flags; public RECT destino, origem; public byte opacidade; public int visivel, soConteudo; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr d, IntPtr o, out IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr t);
    [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr t, out TAM s);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr t, ref PROPS p);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
}
