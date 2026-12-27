using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace BarIsland;

public partial class App : Application
{
    public Config Cfg;
    public Barra Barra;
    public Notch Notch;
    Painel painel;
    Dock dock;
    bool vigia, falhou;
    Forms.NotifyIcon bandeja;
    Mutex unico;
    EventWaitHandle chamar;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        int t = Array.IndexOf(e.Args, "--fotos");
        if (t >= 0) { await Fotos(e.Args[t + 1]); return; }

        unico = new Mutex(true, "BarIsland-unico", out bool primeiro);
        chamar = new EventWaitHandle(false, EventResetMode.AutoReset, "BarIsland-abrir");
        if (!primeiro) { chamar.Set(); Shutdown(); return; }
        ThreadPool.RegisterWaitForSingleObject(chamar, (_, _) => Dispatcher.BeginInvoke(AbrirPainel), null, -1, false);

        ComWindows.Consertar();
        Cfg = Config.Carregar();
        Destacar(Cfg.Destaque);
        Barra = new Barra(Cfg);
        DispatcherUnhandledException += (_, x) =>
        {
            x.Handled = true;
            if (falhou) return; // um aviso só, mesmo que o erro se repita
            falhou = true;
            dock?.Close();
            Barra.Soltar();
            MessageBox.Show("Deu um erro e o BarIsland vai fechar. A barra voltou ao normal.\n\n" + x.Exception.Message, "BarIsland");
            Shutdown();
        };
        Barra.Iniciar();
        Notch = new Notch(Cfg, Barra);
        Notch.Show();
        if (Cfg.Dock.Ativa) LigarDock(true);

        bandeja = new Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath),
            Text = "BarIsland",
            Visible = true,
            ContextMenuStrip = new Forms.ContextMenuStrip()
        };
        bandeja.MouseClick += (_, m) => { if (m.Button == Forms.MouseButtons.Left) AbrirPainel(); };
        var itens = bandeja.ContextMenuStrip.Items;
        itens.Add("Abrir painel", null, (_, _) => AbrirPainel());
        itens.Add("Mostrar/esconder a barra", null, (_, _) => AlternarBarra());
        var inicia = new Forms.ToolStripMenuItem("Iniciar junto com o Windows");
        inicia.Click += (_, _) => { ComWindows.Ligar(!ComWindows.Ligado); painel?.Redesenhar(); };
        bandeja.ContextMenuStrip.Opening += (_, _) => inicia.Checked = ComWindows.Ligado;
        itens.Add(inicia);
        itens.Add("Fechar o BarIsland", null, (_, _) => Shutdown());
        if (!e.Args.Contains("--quieto")) AbrirPainel();
    }

    /// <summary>Troca a cor dos botões e detalhes do programa.</summary>
    public static void Destacar(string cor)
    {
        Current.Resources["Destaque"] = new SolidColorBrush(Barra.LerCor(cor)); // a barra usa a cor exata
        foreach (Window w in Current.Windows) if (w.Resources.Contains("Destaque")) Legivel(w);
    }

    public static bool Clara(Color c) => 0.299 * c.R + 0.587 * c.G + 0.114 * c.B > 165;

    /// <summary>Nas janelas com texto branco em cima da cor, escurece as cores claras demais para dar para ler.</summary>
    public static void Legivel(FrameworkElement w)
    {
        var c = ((SolidColorBrush)Current.Resources["Destaque"]).Color;
        while (Clara(Color.FromRgb((byte)(c.R * 1.2 > 255 ? 255 : c.R * 1.2), (byte)(c.G * 1.2 > 255 ? 255 : c.G * 1.2), (byte)(c.B * 1.2 > 255 ? 255 : c.B * 1.2)))) c = Color.FromRgb((byte)(c.R * 0.93), (byte)(c.G * 0.93), (byte)(c.B * 0.93));
        w.Resources["Destaque"] = new SolidColorBrush(c);
    }

    public bool PainelEmUso => painel?.IsActive == true;

    public void AlternarBarra() { if (dock != null) dock.Alternar(); else Barra.AlternarEscondida(); }

    /// <summary>Troca entre a barra nova e a do Windows.</summary>
    public void LigarDock(bool sim)
    {
        var d = Cfg.Dock;
        d.Ativa = sim;
        if (sim)
        {
            if (d.Fixados == null) { d.Fixados = Fixar(); d.AutoOcultar = Barra.OcultarAuto; }
            if (!vigia) { System.Diagnostics.Process.Start(Environment.ProcessPath, $"--guarda {Environment.ProcessId}"); vigia = true; }
            Barra.Substituir(true);
            if (dock == null) { dock = new Dock(Cfg, Barra) { Musica = Notch.Musica_ }; dock.Show(); } else dock.Montar();
        }
        else
        {
            dock?.Close();
            dock = null;
            Barra.Substituir(false);
        }
        Cfg.Salvar();
        if (painel != null) Dispatcher.BeginInvoke(() => painel?.Redesenhar());
    }

    // Primeira vez: começa com os programas mais comuns que estiverem instalados
    static List<Atalho> Fixar()
    {
        var tem = Programas.Listar();
        return new[] { "Microsoft.VisualStudioCode", "5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App", "Microsoft.Windows.Explorer", "Chrome", "Facebook.InstagramBeta_8xx8rvfyw5nnt!App" }
            .Select(id => tem.FirstOrDefault(p => p.Alvo.Equals(@"shell:AppsFolder\" + id, StringComparison.OrdinalIgnoreCase)))
            .Where(p => p != null).Select(p => new Atalho { Nome = p.Nome, Alvo = p.Alvo }).ToList();
    }

    public void AbrirPainel()
    {
        if (painel == null)
        {
            painel = new Painel(Cfg, Barra, Notch, LigarDock, () => dock?.Remontar());
            painel.Closed += (_, _) => { painel = null; Cfg.Salvar(); };
            painel.Show();
        }
        painel.WindowState = WindowState.Normal;
        painel.Activate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        dock?.Close();
        Barra?.Soltar();
        Cfg?.Salvar();
        if (bandeja != null) { bandeja.Visible = false; bandeja.Dispose(); }
        base.OnExit(e);
    }

    // Só para conferir o visual: desenha as telas em PNG com dados de exemplo, sem tocar na barra.
    async Task Fotos(string pasta)
    {
        var c = new Config { SoMemoria = true, Nota = "Ideias para o próximo vídeo" };
        c.Tarefas.Add(new Tarefa { Texto = "Gravar a voz", Feita = true });
        c.Tarefas.Add(new Tarefa { Texto = "Postar o vídeo", Quando = DateTime.Today.AddDays(1).AddHours(18) });
        var b = new Barra(c);
        var n = new Notch(c, b) { Teste = true };
        n.Show();
        for (int i = 0; i < 4; i++)
        {
            n.Abrir(i);
            await Task.Delay(1800);
            Foto(n, Path.Combine(pasta, $"notch{i}.png"));
        }
        File.WriteAllText(Path.Combine(pasta, "cor-da-musica.txt"), b.CorMusica?.ToString() ?? "nada tocando");
        c.Tarefas.Add(new Tarefa { Texto = "Beber água", Quando = DateTime.Now });
        await Task.Delay(1100);
        Foto(n, Path.Combine(pasta, "aviso.png"));
        n.FecharAviso();
        n.Fechar();
        await Task.Delay(700);
        Foto(n, Path.Combine(pasta, "notch-fechado.png"));
        c.Dock.Fixados = Fixar();
        c.Dock.Ativa = true;
        var d = new Dock(c, b) { Teste = true };
        d.Show();
        await Task.Delay(500);
        Foto(d, Path.Combine(pasta, "dock-baixo.png"));
        c.Dock.Borda = "esquerda"; c.Dock.CantosSeparados = true; c.Dock.Cantos = new[] { 0, 100, 40, 0 }; c.Dock.IconeCanto = 100; c.Dock.Marca = "linha";
        c.Dock.ContornoPx = 3; c.Dock.ContornoCor = "#EAB308"; c.ModoCor = "degrade"; c.Dock.Fundo = 100; c.Dock.Aura = "neon"; c.Dock.AuraForca = 80; c.Dock.BotaoTarefas = c.Dock.BotaoMusica = c.Dock.BotaoMesa = c.Dock.BotaoLixeira = true; b.Aplicar2();
        d.Montar();
        await Task.Delay(500);
        Foto(d, Path.Combine(pasta, "dock-esquerda.png"));
        d.Close();
        var p = new Painel(c, b, n, _ => { }, () => { });
        p.Show();
        for (int i = 0; i < 10; i++)
        {
            p.Ir(i);
            await Task.Delay(400);
            Foto(p, Path.Combine(pasta, $"pagina{i}.png"));
        }
        var x = new Escolher((_, _) => { });
        x.Show();
        await Task.Delay(1500);
        Foto(x, Path.Combine(pasta, "escolher.png"));
        Shutdown();
    }

    static void Foto(Window w, string arq)
    {
        var alvo = (FrameworkElement)w.Content;
        var bmp = new RenderTargetBitmap((int)(alvo.ActualWidth * 1.5), (int)(alvo.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32);
        bmp.Render(alvo);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var f = File.Create(arq);
        enc.Save(f);
    }
}
