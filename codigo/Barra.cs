using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BarIsland;

/// <summary>Tudo que mexe na barra de tarefas do Windows.</summary>
public class Barra
{
    public const string Avancado = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    public const string Pesquisa = @"Software\Microsoft\Windows\CurrentVersion\Search";
    public const string Tema = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    const string ChaveOcultar = "ocultar";

    readonly Config cfg;
    readonly DispatcherTimer timer = new();
    bool corAplicada;
    double matiz;
    /// <summary>Cor da capa da música que está tocando (null = nada tocando).</summary>
    public Color? CorMusica;
    public bool Escondida { get; private set; }

    /// <summary>Cor calculada agora (null = padrão) e se deve ficar normal por causa de janela maximizada.</summary>
    public Color? CorAtual { get; private set; }
    public bool Normal { get; private set; }
    public event Action Mudou;
    bool substituida;
    DateTime espiarAte;
    public bool Espiando => substituida && DateTime.Now < espiarAte;

    public Barra(Config c)
    {
        cfg = c;
        timer.Tick += (_, _) => Aplicar(true);
    }

    public void Iniciar() { Aplicar(); timer.Start(); }

    // ---------- aparência ----------
    public void Aplicar() => Aplicar(false);
    void Aplicar(bool doRelogio)
    {
        var ritmo = TimeSpan.FromMilliseconds(cfg.ModoCor == "arcoiris" ? 120 : 700);
        if (timer.Interval != ritmo) timer.Interval = ritmo;
        bool normal = cfg.NormalMaximizada && JanelaDaFrente() != Frente.Normal;
        Color? cor = normal ? null : cfg.ModoCor switch
        {
            "cor" or "degrade" => LerCor(cfg.Cor),
            "arcoiris" => DeMatiz(matiz = (matiz + 1.5) % 360),
            "horario" => PorHorario(DateTime.Now.Hour),
            "musica" => CorMusica,
            _ => null
        };
        // Avisa sempre que alguém pediu; no relógio, só se a cor mudou de verdade
        bool igual = CorAtual == cor && Normal == normal;
        CorAtual = cor; Normal = normal;
        if (!doRelogio || !igual) Mudou?.Invoke();
        if (substituida) { ManterEscondida(); return; }
        foreach (var h in Originais())
        {
            if (cor is Color c) Acento(h, 1, 0xFF000000u | (uint)(c.B << 16) | (uint)(c.G << 8) | c.R);
            else if (corAplicada) Acento(h, 0, 0);
            Opacidade(h, normal ? 100 : cfg.Opacidade);
        }
        corAplicada = cor != null;
    }

    /// <summary>Para as fotos de teste: define a cor sem tocar na barra do Windows.</summary>
    public void Aplicar2() { CorAtual = LerCor(cfg.Cor); Mudou?.Invoke(); }

    public static Color LerCor(string s)
    {
        try { return (Color)ColorConverter.ConvertFromString(s); } catch { return Colors.MediumPurple; }
    }

    static Color PorHorario(int h) => h switch
    {
        >= 5 and < 8 => Color.FromRgb(230, 120, 90),
        >= 8 and < 16 => Color.FromRgb(30, 120, 220),
        >= 16 and < 19 => Color.FromRgb(235, 110, 30),
        >= 19 and < 22 => Color.FromRgb(110, 40, 160),
        _ => Color.FromRgb(15, 20, 70)
    };

    static Color DeMatiz(double h)
    {
        byte F(double n)
        {
            double k = (n + h / 60) % 6;
            return (byte)(255 * (1 - Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1))));
        }
        return Color.FromRgb(F(5), F(3), F(1));
    }

    static void Opacidade(IntPtr h, int pct)
    {
        int ex = GetWindowLong(h, -20);
        bool camada = (ex & 0x80000) != 0;
        if (pct >= 100)
        {
            if (!camada) return;
            SetLayeredWindowAttributes(h, 0, 255, 2);
            SetWindowLong(h, -20, ex & ~0x80000);
            return;
        }
        if (!camada) SetWindowLong(h, -20, ex | 0x80000);
        SetLayeredWindowAttributes(h, 0, (byte)(Math.Max(20, pct) * 255 / 100), 2);
    }

    static void Acento(IntPtr h, int estado, uint cor)
    {
        var a = new ACCENT { estado = estado, flags = 2, cor = cor };
        int t = Marshal.SizeOf(a);
        IntPtr p = Marshal.AllocHGlobal(t);
        try
        {
            Marshal.StructureToPtr(a, p, false);
            var d = new WCA { attr = 19, dados = p, tam = t };
            SetWindowCompositionAttribute(h, ref d);
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    // ---------- troca pela barra nova ----------
    public void Substituir(bool sim)
    {
        if (sim == substituida) return;
        if (sim)
        {
            // Tira cor e opacidade da original e deixa em "ocultar", para ela não guardar espaço na tela
            foreach (var h in Originais()) { if (corAplicada) Acento(h, 0, 0); Opacidade(h, 100); }
            corAplicada = false;
            cfg.Dock.OcultarAntes ??= OcultarAuto ? 1 : 0;
            cfg.Salvar();
            GravarOcultar(true);
            substituida = true;
            Escondida = false;
            Esconder(true);
            Reesconder();
        }
        else
        {
            substituida = false;
            Devolver(cfg);
        }
        Aplicar();
    }

    /// <summary>Mostra a barra do Windows de novo. Também usado pelo vigia se o programa for encerrado à força.</summary>
    public static void Devolver(Config c)
    {
        foreach (var h in Originais()) Opacidade(h, 100);
        Esconder(false);
        if (c.Dock.OcultarAntes is int o) GravarOcultar(o == 1);
        c.Dock.OcultarAntes = null;
        c.Salvar();
    }

    static void Esconder(bool sim) { foreach (var h in Originais()) ShowWindow(h, sim ? 0 : 8); }

    const string JanelaOcultos = "TopLevelWindowForOverflowXamlIsland";

    /// <summary>A janelinha dos ícones escondidos está aberta (ou abrindo).</summary>
    public bool OcultosAbertos { get; private set; }
    bool fecharOcultos;

    /// <summary>
    /// Abre só a janelinha dos ícones escondidos, perto do ponto dado. Ela pertence à barra do Windows,
    /// que por isso fica ligada, mas invisível, enquanto a janelinha estiver aberta.
    /// </summary>
    public async void AbrirOcultos(int x, int y, string borda)
    {
        if (!substituida) return;
        if (OcultosAbertos) { fecharOcultos = true; return; } // segundo clique fecha
        OcultosAbertos = true;
        fecharOcultos = false;
        var antes = GetForegroundWindow();
        try
        {
            foreach (var h in Originais())
            {
                SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80000);
                SetLayeredWindowAttributes(h, 0, 0, 2);
            }
            Esconder(false);
            BarIsland.Janelas.Win(0x42); // Win+B: foco na setinha original
            bool abriu = await Esperar(() => ClasseDaFrente() == "Shell_TrayWnd", 900);
            if (abriu)
            {
                BarIsland.Janelas.Tecla(0x0D);
                abriu = await Esperar(() => IsWindowVisible(FindWindow(JanelaOcultos, null)), 1200);
            }
            if (!abriu)
            {
                // Não deu: mostra a barra do Windows por uns segundos, como último recurso
                foreach (var h in Originais()) Opacidade(h, 100);
                espiarAte = DateTime.Now.AddSeconds(6);
                return;
            }
            var j = FindWindow(JanelaOcultos, null);
            for (int i = 0; IsWindowVisible(j) && substituida; i++)
            {
                if (i < 8) Encostar(j, x, y, borda); // o Windows ainda ajusta o lugar logo que ela abre
                if (fecharOcultos)
                {
                    fecharOcultos = false;
                    // Ela fecha ao perder o foco, que volta para a janela em uso antes. Se não fechar, tenta o Esc
                    if (antes != IntPtr.Zero) BarIsland.Janelas.Focar(antes);
                    if (!await Esperar(() => !IsWindowVisible(j), 350) && ClasseDaFrente() is JanelaOcultos or "Shell_TrayWnd")
                    {
                        BarIsland.Janelas.Tecla(0x1B);
                        await Esperar(() => !IsWindowVisible(j), 350);
                    }
                }
                await System.Threading.Tasks.Task.Delay(i < 8 ? 30 : 60);
            }
        }
        finally
        {
            OcultosAbertos = false;
            if (substituida && DateTime.Now >= espiarAte)
            {
                Esconder(true);
                foreach (var h in Originais()) Opacidade(h, 100);
            }
        }
    }

    static async System.Threading.Tasks.Task<bool> Esperar(Func<bool> pronto, int ms)
    {
        for (int t = 0; t < ms; t += 20)
        {
            if (pronto()) return true;
            await System.Threading.Tasks.Task.Delay(20);
        }
        return pronto();
    }

    static void Encostar(IntPtr j, int x, int y, string borda)
    {
        GetWindowRect(j, out RECT r);
        int w = r.r - r.l, a = r.b - r.t;
        int nx = borda switch { "esquerda" => x, "direita" => x - w, _ => x - w / 2 };
        int ny = borda switch { "cima" => y, "baixo" => y - a, _ => y - a / 2 };
        nx = Math.Clamp(nx, 0, Math.Max(0, GetSystemMetrics(0) - w));
        ny = Math.Clamp(ny, 0, Math.Max(0, GetSystemMetrics(1) - a));
        if (nx != r.l || ny != r.t) SetWindowPos(j, IntPtr.Zero, nx, ny, 0, 0, 0x15);
    }

    static string ClasseDaFrente()
    {
        var sb = new StringBuilder(64);
        GetClassName(GetForegroundWindow(), sb, 64);
        return sb.ToString();
    }

    // Ao mudar uma opção, o Explorer costuma mostrar a barra dele de novo: esconde sem esperar o relógio
    async void Reesconder()
    {
        for (int i = 0; i < 40 && substituida; i++) { ManterEscondida(); await System.Threading.Tasks.Task.Delay(50); }
    }

    void ManterEscondida()
    {
        if (OcultosAbertos) return;
        if (DateTime.Now < espiarAte)
        {
            if (ClasseDaFrente() is "Shell_TrayWnd" or JanelaOcultos) espiarAte = DateTime.Now.AddSeconds(2);
            return;
        }
        foreach (var h in Originais()) if (IsWindowVisible(h)) ShowWindow(h, 0);
    }

    /// <summary>Guarda espaço na borda para as janelas maximizadas não cobrirem a barra nova (0 = libera).</summary>
    public static void Reservar(IntPtr h, int borda, int px)
    {
        var d = Novo();
        d.hwnd = h;
        SHAppBarMessage(1, ref d);
        if (px <= 0) return;
        SHAppBarMessage(0, ref d);
        int w = GetSystemMetrics(0), a = GetSystemMetrics(1);
        d.borda = (uint)borda;
        d.rc = new RECT { l = borda == 2 ? w - px : 0, t = borda == 3 ? a - px : 0, r = borda == 0 ? px : w, b = borda == 1 ? px : a };
        SHAppBarMessage(3, ref d);
    }

    public void AlternarEscondida() => Mostrar(Escondida);

    void Mostrar(bool sim)
    {
        Escondida = !sim;
        foreach (var h in Originais()) ShowWindow(h, sim ? 8 : 0);
    }

    /// <summary>Devolve a barra ao visual do Windows (usado ao fechar o programa).</summary>
    public void Soltar()
    {
        timer.Stop();
        if (substituida) { substituida = false; Devolver(cfg); return; }
        foreach (var h in Originais())
        {
            if (corAplicada) Acento(h, 0, 0);
            Opacidade(h, 100);
        }
        corAplicada = false;
        if (Escondida) Mostrar(true);
    }

    // ---------- opções do Windows ----------
    public static int Ler(string chave, string nome, int padrao)
    {
        using var k = Registry.CurrentUser.OpenSubKey(chave);
        return k?.GetValue(nome) is int v ? v : padrao;
    }

    public void Definir(string chave, string nome, int valor)
    {
        using var k = Registry.CurrentUser.CreateSubKey(chave);
        string id = chave + "|" + nome;
        if (!cfg.Originais.ContainsKey(id))
        {
            cfg.Originais[id] = k.GetValue(nome) as int?;
            cfg.Salvar();
        }
        k.SetValue(nome, valor, RegistryValueKind.DWord);
        Avisar();
        Reesconder();
    }

    public static bool OcultarAuto
    {
        get { var d = Novo(); return ((int)SHAppBarMessage(4, ref d) & 1) != 0; }
    }

    static void GravarOcultar(bool v)
    {
        var d = Novo();
        d.hwnd = FindWindow("Shell_TrayWnd", null);
        d.lparam = (IntPtr)(v ? 1 : 2);
        SHAppBarMessage(10, ref d);
    }

    public void DefinirOcultar(bool v)
    {
        if (cfg.Originais.TryAdd(ChaveOcultar, OcultarAuto ? 1 : 0)) cfg.Salvar();
        GravarOcultar(v);
    }

    public void RestaurarTudo()
    {
        foreach (var (id, v) in cfg.Originais)
        {
            if (id == ChaveOcultar) { GravarOcultar(v == 1); continue; }
            var p = id.Split('|');
            using var k = Registry.CurrentUser.CreateSubKey(p[0]);
            if (v is int n) k.SetValue(p[1], n, RegistryValueKind.DWord);
            else k.DeleteValue(p[1], false);
        }
        cfg.Originais.Clear();
        cfg.ModoCor = "padrao";
        cfg.Opacidade = 100;
        cfg.NormalMaximizada = false;
        cfg.Salvar();
        Aplicar();
        if (Escondida) Mostrar(true);
        Avisar();
    }

    static void Avisar()
    {
        foreach (var s in new[] { "TraySettings", "ImmersiveColorSet" })
            SendMessageTimeout((IntPtr)0xFFFF, 0x1A, IntPtr.Zero, s, 2, 200, out _);
    }

    // ---------- janelas ----------
    static IEnumerable<IntPtr> Originais()
    {
        var l = new List<IntPtr>();
        var h = FindWindow("Shell_TrayWnd", null);
        if (h != IntPtr.Zero) l.Add(h);
        h = IntPtr.Zero;
        while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) l.Add(h);
        return l;
    }

    public enum Frente { Normal, Maximizada, TelaCheia }

    // Partes do próprio Windows (fundo da tela, barra, menu Iniciar), que não contam como janela
    static readonly string[] DoWindows = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", JanelaOcultos };

    /// <summary>Diz se a janela da frente (na tela principal) está maximizada ou em tela cheia.</summary>
    public static Frente JanelaDaFrente()
    {
        var h = GetForegroundWindow();
        if (h == IntPtr.Zero) return Frente.Normal;
        var sb = new StringBuilder(64);
        GetClassName(h, sb, 64);
        if (DoWindows.Contains(sb.ToString()))
            return Frente.Normal;
        GetWindowThreadProcessId(h, out uint pid);
        if (pid == Environment.ProcessId) return Frente.Normal;
        if (MonitorFromWindow(h, 2) != MonitorFromPoint(0, 1)) return Frente.Normal;
        // Com a barra em "ocultar", uma janela maximizada também cobre a tela toda;
        // o que diferencia a tela cheia de verdade é não ter barra de título.
        bool titulo = (GetWindowLong(h, -16) & 0xC00000) == 0xC00000;
        if (IsZoomed(h) && titulo) return Frente.Maximizada;
        GetWindowRect(h, out RECT r);
        bool cobre = r.l <= 0 && r.t <= 0 && r.r >= GetSystemMetrics(0) && r.b >= GetSystemMetrics(1);
        return cobre ? Frente.TelaCheia : IsZoomed(h) ? Frente.Maximizada : Frente.Normal;
    }

    /// <summary>Tem janela de outro programa neste pedaço da tela (em pixels), mesmo que não seja a da frente?</summary>
    public static bool Ocupado(int l, int t, int r, int b)
    {
        bool achou = false;
        EnumWindows((h, _) => !(achou = Ocupa(h, l, t, r, b)), IntPtr.Zero);
        return achou;
    }

    internal static bool Ocupa(IntPtr h, int l, int t, int r, int b)
    {
        if (!IsWindowVisible(h) || IsIconic(h)) return false;
        // Fora: janelinhas de ferramenta, as que não recebem foco e as que deixam o clique passar
        if ((GetWindowLong(h, -20) & (0x80 | 0x20 | 0x08000000)) != 0) return false;
        if (!GetWindowRect(h, out RECT w) || w.l >= r || w.r <= l || w.t >= b || w.b <= t) return false;
        GetWindowThreadProcessId(h, out uint pid);
        if (pid == Environment.ProcessId) return false;
        if (DwmGetWindowAttribute(h, 14, out int oculta, 4) == 0 && oculta != 0) return false; // outra área de trabalho, app suspenso
        var sb = new StringBuilder(64);
        GetClassName(h, sb, 64);
        return !DoWindows.Contains(sb.ToString());
    }

    static ABD Novo() { var d = new ABD(); d.cb = Marshal.SizeOf(d); return d; }

    [StructLayout(LayoutKind.Sequential)] struct ACCENT { public int estado, flags; public uint cor; public int anim; }
    [StructLayout(LayoutKind.Sequential)] struct WCA { public int attr; public IntPtr dados; public int tam; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential)] struct ABD { public int cb; public IntPtr hwnd; public uint msg, borda; public RECT rc; public IntPtr lparam; }
    [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(IntPtr h, ref WCA d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string n);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint k, byte a, uint f);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(uint m, ref ABD d);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(long p, uint f);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    delegate bool Cada(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(Cada c, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
}
