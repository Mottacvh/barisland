using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Media.Control;

namespace BarIsland;

public partial class Notch : Window
{
    static readonly CultureInfo Br = new("pt-BR");
    readonly Config cfg;
    readonly Barra barra;
    readonly DispatcherTimer tique = new() { Interval = TimeSpan.FromMilliseconds(500) };
    readonly DispatcherTimer rapido = new() { Interval = TimeSpan.FromMilliseconds(100) };
    readonly DispatcherTimer espera = new();
    readonly DispatcherTimer topo = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly DispatcherTimer salvar = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly Stopwatch crono = new();
    readonly Grid[] paginas;
    readonly TextBlock[] medidas = new TextBlock[4];
    readonly ProgressBar[] barras = new ProgressBar[4];
    IntPtr hwnd;
    bool aberto, fino, lendoMusica, mexendoSom, avisouBateria;
    Action adiar;
    int aba;
    int minutos = 5;
    DateTime? fimTimer;
    DateTime leuMusica;
    GlobalSystemMediaTransportControlsSessionManager midias;
    GlobalSystemMediaTransportControlsSession sessao;
    string faixa, tocando;
    ulong ociosoAntes, totalAntes;

    public bool Teste;
    public bool TeclasOk { get; private set; } = true;

    public Notch(Config c, Barra b)
    {
        cfg = c; barra = b;
        InitializeComponent();
        App.Legivel(this);
        PrepararIlha();
        paginas = new[] { P0, P1, P2, P3 };
        string[] nomes = { "CPU", "Memória", "Bateria", "Disco C:" };
        for (int i = 0; i < 4; i++)
        {
            var s = new StackPanel { Margin = new Thickness(4, 0, 4, 0) };
            s.Children.Add(new TextBlock { Text = nomes[i], Foreground = (Brush)FindResource("Suave") });
            s.Children.Add(medidas[i] = new TextBlock { FontSize = 20, FontWeight = FontWeights.SemiBold, Text = "..." });
            s.Children.Add(barras[i] = new ProgressBar { Maximum = 100, Margin = new Thickness(0, 3, 0, 0) });
            Medidores.Children.Add(s);
        }
        NotaTxt.Text = cfg.Nota;
        Aba0.IsChecked = true;
        MontarTarefas(); MontarAtalhos(); TextoTimer();

        SourceInitialized += (_, _) => Preparar();
        Deactivated += (_, _) => { if (aberto && !Dentro()) Fechar(); };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && aberto) Fechar(); };
        espera.Tick += (_, _) =>
        {
            espera.Stop();
            if (Teste) return;
            if (!aberto && Ilha.IsMouseOver) Abrir(aba);
            else if (aberto && !Ilha.IsMouseOver && !(IsActive && Keyboard.FocusedElement is TextBox))
            {
                if (Dentro()) espera.Start(); // no vão acima da ilha: continua aberta, mas segue conferindo
                else Fechar();
            }
        };
        salvar.Tick += (_, _) => { salvar.Stop(); cfg.Salvar(); };
        rapido.Tick += (_, _) => TextoCrono();
        tique.Tick += (_, _) => Tique();
        Formato();
        Tique();
        tique.Start();
        topo.Tick += (_, _) => VerTopo();
        topo.Start();
    }

    void Preparar()
    {
        hwnd = new WindowInteropHelper(this).Handle;
        Barra.SetWindowLong(hwnd, -20, Barra.GetWindowLong(hwnd, -20) | 0x80); // fora do Alt+Tab
        if (Teste) return;
        HwndSource.FromHwnd(hwnd).AddHook((IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) =>
        {
            if (m != 0x312) return IntPtr.Zero;
            ok = true;
            if ((int)w == 1) (Application.Current as App)?.AlternarBarra();
            else if (aberto) Fechar();
            else { Abrir(aba); Activate(); }
            return IntPtr.Zero;
        });
        bool a = Barra.RegisterHotKey(hwnd, 1, 0x4003, 0x42), b = Barra.RegisterHotKey(hwnd, 2, 0x4003, 0x4E);
        TeclasOk = a && b;
    }

    // ---------- abrir e fechar ----------
    // Cada valor anda como uma mola: se o alvo muda no meio do caminho, ele segue do ponto e da velocidade em que está
    class Mola
    {
        public double X, V, Alvo;
        public void Andar(double dt, double rapidez, double freio)
        {
            V += (rapidez * rapidez * (Alvo - X) - 2 * freio * rapidez * V) * dt;
            X += V * dt;
        }
        public bool Parou(double folga) => Math.Abs(Alvo - X) < folga && Math.Abs(V) < folga * 20;
        public void Chegar() { X = Alvo; V = 0; }
    }
    readonly Mola mLarg = new(), mAlt = new(), mCanto = new(), mCheio = new(), mMini = new() { X = 1 }, mAviso = new(), mDist = new(), mRapido = new();
    readonly ScaleTransform escala = new(1, 1);
    bool mexendo, lerDepois, avisoAntes;
    TimeSpan ultimoQuadro;

    void Animar()
    {
        bool aviso = Aviso.Visibility == Visibility.Visible;
        var (w, h) = aviso ? (500, 130) : aberto ? (560, 280) : rapido_ ?? (fino ? (130, 6) : (EhIlha ? LarguraIlha : cfg.NotchLargura, (double)(EhIlha ? cfg.IlhaAltura : cfg.NotchAltura)));
        mLarg.Alvo = w; mAlt.Alvo = h;
        mCanto.Alvo = Math.Min(h / 2, EhIlha ? 34 : cfg.NotchCanto * 0.4);
        mDist.Alvo = !EhIlha ? 0 : fino && !aviso && !aberto && rapido_ == null ? 0 : Math.Clamp(cfg.IlhaDistancia, 0, 40);
        mRapido.Alvo = rapido_ != null && !aviso && !aberto ? 1 : 0;
        mCheio.Alvo = aberto && !aviso ? 1 : 0;
        mMini.Alvo = aviso || aberto || fino || rapido_ != null ? 0 : 1;
        mAviso.Alvo = aviso ? 1 : 0;
        if (aviso && !avisoAntes) mAviso.X = 0;
        avisoAntes = aviso;
        Cheio.IsHitTestVisible = mCheio.Alvo == 1;
        if (mLarg.X == 0) { foreach (var m in Molas()) m.Chegar(); Desenhar(); return; } // primeira vez: sem movimento
        if (mexendo || Molas().All(m => m.X == m.Alvo)) return;
        mexendo = true;
        ultimoQuadro = TimeSpan.Zero;
        // Durante o movimento o conteúdo vira uma imagem pronta, em vez de ser redesenhado a cada quadro
        Cheio.RenderTransformOrigin = new Point(0.5, 0); Cheio.RenderTransform = escala;
        Cheio.CacheMode = new BitmapCache(VisualTreeHelper.GetDpi(this).DpiScaleX);
        CompositionTarget.Rendering += Quadro;
    }

    Mola[] Molas() => new[] { mLarg, mAlt, mCanto, mCheio, mMini, mAviso, mDist, mRapido };

    void Quadro(object s, EventArgs e)
    {
        var agora = ((RenderingEventArgs)e).RenderingTime;
        if (agora == ultimoQuadro) return;
        double dt = ultimoQuadro == TimeSpan.Zero ? 1 / 60.0 : Math.Min((agora - ultimoQuadro).TotalSeconds, 0.05);
        ultimoQuadro = agora;
        bool abrindo = mAlt.Alvo > 100 || rapido_ != null;
        const int passos = 8;
        for (int i = 0; i < passos; i++)
        {
            double d = dt / passos;
            // Abrindo passa um tiquinho do ponto e volta; fechando chega direto
            foreach (var m in new[] { mLarg, mAlt }) m.Andar(d, abrindo ? 15 : 25, abrindo ? 0.78 : 1);
            mCanto.Andar(d, abrindo ? 17 : 25, 1);
            mCheio.Andar(d, abrindo ? 13 : 30, 1);
            mMini.Andar(d, abrindo ? 30 : 20, 1);
            mAviso.Andar(d, 13, 1);
            mDist.Andar(d, abrindo ? 17 : 25, 1);
            mRapido.Andar(d, rapido_ != null ? 14 : 30, 1);
        }
        if (mLarg.Parou(0.3) && mAlt.Parou(0.3) && mCanto.Parou(0.2) && mCheio.Parou(0.01) && mMini.Parou(0.01) && mAviso.Parou(0.01) && mDist.Parou(0.2) && mRapido.Parou(0.01))
        {
            foreach (var m in Molas()) m.Chegar();
            CompositionTarget.Rendering -= Quadro;
            mexendo = false;
            Desenhar();
            Cheio.CacheMode = null;
            if (lerDepois) { lerDepois = false; Tique(); }
            return;
        }
        Desenhar();
    }

    void Desenhar()
    {
        Ilha.Width = Math.Clamp(mLarg.X, 1, Width); Ilha.Height = Math.Clamp(mAlt.X, 1, Height - Math.Max(0, mDist.X));
        Ilha.Margin = new Thickness(0, Math.Max(0, mDist.X), 0, 0);
        double r = Math.Max(0, Math.Min(mCanto.X, Ilha.Height / 2));
        Ilha.CornerRadius = EhIlha ? new CornerRadius(r) : new CornerRadius(0, 0, r, r);
        // Recorta o conteúdo na mesma curva, para nada escapar pelos cantos
        double f = Ilha.BorderThickness.Left, wi = Math.Max(0, Ilha.Width - 2 * f), hi = Math.Max(0, Ilha.Height - 2 * f), ri = Math.Max(0, r - f);
        Ilha.Child.Clip = new RectangleGeometry(EhIlha ? new Rect(0, 0, wi, hi) : new Rect(0, -ri - 1, wi, hi + ri + 1), ri, ri);
        static void Por(UIElement e, double o)
        {
            o = Math.Clamp(o, 0, 1);
            var v = o < 0.01 ? Visibility.Hidden : Visibility.Visible; // Hidden deixa o conteúdo já medido, pronto para abrir
            if (e.Visibility != v) e.Visibility = v;
            e.Opacity = o;
        }
        Por(Cheio, mCheio.X); Por(Mini, EhIlha ? 0 : mMini.X); Por(MiniIlha, EhIlha ? mMini.X : 0); Por(PainelRapido, mRapido.X);
        Aviso.Opacity = Math.Clamp(mAviso.X, 0, 1);
        escala.ScaleX = escala.ScaleY = 0.9 + 0.1 * Math.Clamp(mCheio.X, 0, 1);
    }

    /// <summary>Aplica tamanho, cantos e cor escolhidos no painel.</summary>
    public void Formato()
    {
        var c = Barra.LerCor(EhIlha ? cfg.IlhaCor : cfg.NotchCor);
        c.A = (byte)((EhIlha ? cfg.IlhaFundo : cfg.NotchFundo) * 255 / 100);
        Ilha.Background = new SolidColorBrush(c);
        Mini.Height = cfg.NotchAltura;
        FormatoIlha();
        Animar();
        if (!mexendo) Desenhar();
    }

    public void Abrir(int qual)
    {
        aberto = true;
        fimRapido.Stop(); rapido_ = null;
        ((RadioButton)FindName("Aba" + qual)).IsChecked = true;
        Animar();
        Tique();
    }

    public void Fechar() { aberto = false; Animar(); }

    /// <summary>O mouse está na ilha ou no vão entre ela e o topo da tela.</summary>
    bool Dentro()
    {
        if (Ilha.IsMouseOver) return true;
        var c = System.Windows.Forms.Cursor.Position;
        var p = PointFromScreen(new Point(c.X, c.Y));
        return Math.Abs(p.X - ActualWidth / 2) <= Ilha.Width / 2 && p.Y >= 0 && p.Y <= Ilha.Margin.Top + Ilha.Height;
    }

    void Esperar(int ms) { espera.Stop(); espera.Interval = TimeSpan.FromMilliseconds(ms); espera.Start(); }
    void Entrou(object s, MouseEventArgs e) => Esperar(fino ? 150 : 120);
    void Entrou(object s, DragEventArgs e) => Abrir(3);
    void Saiu(object s, MouseEventArgs e) => Esperar(100);

    void Aba(object s, RoutedEventArgs e)
    {
        aba = ((RadioButton)s).Name[3] - '0';
        for (int i = 0; i < 4; i++) paginas[i].Visibility = i == aba ? Visibility.Visible : Visibility.Collapsed;
    }

    void Config_Click(object s, RoutedEventArgs e) { Fechar(); (Application.Current as App)?.AbrirPainel(); }

    // ---------- a cada meio segundo ----------
    void Tique()
    {
        var agora = DateTime.Now;
        // Fechado e sem contagem, basta uma vez por segundo
        var ritmo = TimeSpan.FromMilliseconds(aberto || fimTimer != null || crono.IsRunning ? 500 : 1000);
        if (tique.Interval != ritmo) tique.Interval = ritmo;
        MiniHora.Text = agora.ToString("HH:mm");
        Hora.Text = agora.ToString("HH:mm:ss");
        Data.Text = agora.ToString("dddd, d 'de' MMMM", Br);
        if (fimTimer is DateTime f)
        {
            if (agora >= f) { fimTimer = null; Avisar("O timer acabou!", () => fimTimer = DateTime.Now.AddMinutes(5)); }
            TextoTimer();
        }
        foreach (var t in cfg.Tarefas.Where(t => !t.Feita && !t.Avisado && t.Quando <= agora).ToList())
        {
            t.Avisado = true; cfg.Salvar(); Avisar("Lembrete: " + t.Texto, () => { t.Quando = DateTime.Now.AddMinutes(5); t.Avisado = false; cfg.Salvar(); MontarTarefas(); });
        }
        var luz = System.Windows.Forms.SystemInformation.PowerStatus;
        if (luz.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online || luz.BatteryLifePercent > 0.2) avisouBateria = false;
        else if (cfg.AvisoBateria && !avisouBateria && !Teste) { avisouBateria = true; Avisar($"Bateria em {luz.BatteryLifePercent:P0}. Coloque para carregar.", null); }
        MiniInfo.Text = fimTimer != null ? "⏱ " + TimerTxt.Text : crono.IsRunning ? "⏱ " + crono.Elapsed.ToString(@"mm\:ss") : tocando ?? "";

        double meio = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        if (Left != meio) Left = meio;
        if (Top != 0) Top = 0;
        bool avisando = Aviso.Visibility == Visibility.Visible;
        var frente = Teste ? Barra.Frente.Normal : Barra.JanelaDaFrente();
        bool mostrar = avisando || (cfg.NotchAtivo && frente != Barra.Frente.TelaCheia) || aberto;
        Ilha.Visibility = mostrar ? Visibility.Visible : Visibility.Collapsed;
        VerTopo();
        if (mostrar && hwnd != IntPtr.Zero && !Teste) Barra.SetWindowPos(hwnd, (IntPtr)(-1), 0, 0, 0, 0, 0x13);

        AtualizarIlha();
        // Ler música e sistema no meio do movimento faz ele engasgar
        if (mexendo) { lerDepois = true; return; }
        // Aberto lê sempre; fechado, a cada 3 segundos
        if (aberto || ((cfg.NotchAtivo || cfg.ModoCor == "musica") && (agora - leuMusica).TotalSeconds >= 3)) { leuMusica = agora; _ = LerMusica(); }
        if (aberto && aba == 3) LerSistema();
        if (aberto && aba == 0) LerSom();
    }

    /// <summary>Vira uma linha fina quando tem janela embaixo, para não cobrir abas e botões dela.</summary>
    void VerTopo()
    {
        if (!cfg.NotchAtivo) return;
        bool novo = cfg.Dock.Ativa && cfg.Dock.Borda == "cima" && !Teste;
        if (!novo && (EhIlha ? cfg.IlhaEncolher : cfg.NotchEncolher) && !Teste)
        {
            double z = VisualTreeHelper.GetDpi(this).DpiScaleX, meio = SystemParameters.PrimaryScreenWidth / 2;
            double lado = (EhIlha ? LarguraIlha : cfg.NotchLargura) / 2, pe = EhIlha ? cfg.IlhaDistancia + cfg.IlhaAltura : cfg.NotchAltura;
            novo = Barra.Ocupado((int)((meio - lado) * z), 0, (int)((meio + lado) * z), (int)(pe * z));
        }
        if (novo != fino) { fino = novo; Animar(); }
    }

    // ---------- música ----------
    async Task LerMusica()
    {
        if (lendoMusica) return;
        lendoMusica = true;
        try
        {
            midias ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var todas = midias.GetSessions();
            bool Toca(GlobalSystemMediaTransportControlsSession x) => x.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            bool Spotify(GlobalSystemMediaTransportControlsSession x) => x.SourceAppUserModelId.Contains("spotify", StringComparison.OrdinalIgnoreCase);
            // Vídeo travado diz que está tocando, mas com velocidade 0: não pode passar na frente do que toca de verdade
            bool Anda(GlobalSystemMediaTransportControlsSession x) => Toca(x) && x.GetPlaybackInfo().PlaybackRate != 0;
            bool Travada(GlobalSystemMediaTransportControlsSession x) => Toca(x) && !Anda(x);
            // Sem nada tocando, continua no último player: senão, ao pausar, os botões passariam a mandar em outro
            sessao = todas.FirstOrDefault(x => Spotify(x) && Anda(x)) ?? todas.FirstOrDefault(Anda)
                ?? todas.FirstOrDefault(x => x.SourceAppUserModelId == ultimo)
                ?? todas.FirstOrDefault(Spotify) ?? todas.FirstOrDefault(x => !Travada(x)) ?? todas.FirstOrDefault();
            ultimo = sessao?.SourceAppUserModelId;
            if (sessao == null) { SemMusica(); return; }
            bool toca = Toca(sessao);
            var p = await sessao.TryGetMediaPropertiesAsync();
            Controles.Visibility = Tempo.Visibility = Visibility.Visible;
            Musica.Text = string.IsNullOrEmpty(p.Title) ? "Sem título" : p.Title;
            Artista.Text = DateTime.Now < semResposta ? "O player não respondeu. Recarregue a página ou o app da música." : p.Artist;
            Tocar.Content = toca ? "\uE769" : "\uE768";
            tocando = toca ? "♪ " + p.Title : null;
            var pode = Pode();
            PularBt.IsEnabled = pode?.IsNextEnabled == true;
            PularBt.ToolTip = PularBt.IsEnabled ? "Pular" : "O que está tocando não tem próxima";
            bool mexe = pode?.IsPlaybackPositionEnabled == true;
            VoltarBt.IsEnabled = pode?.IsPreviousEnabled == true || mexe;
            VoltarBt.ToolTip = pode?.IsPreviousEnabled == true ? "Voltar" : mexe ? "Voltar ao começo" : "O que está tocando não tem anterior";
            var t = sessao.GetTimelineProperties();
            var pos = t.Position + (toca ? (DateTimeOffset.Now - t.LastUpdatedTime) * (sessao.GetPlaybackInfo().PlaybackRate ?? 1) : TimeSpan.Zero);
            if (pos > t.EndTime) pos = t.EndTime;
            if (alvo is TimeSpan quer)
            {
                // Até o player confirmar, mostra o ponto pedido, para a bolinha não pular para trás
                if (Math.Abs((pos - quer).TotalSeconds) < 3) alvo = null;
                else if ((DateTime.Now - pediuAlvo).TotalSeconds > 2) { alvo = null; semResposta = DateTime.Now.AddSeconds(5); }
                else pos = quer;
            }
            duracao = t.EndTime;
            Linha.IsEnabled = mexe && duracao > TimeSpan.Zero;
            Menos10.Visibility = Mais10.Visibility = Linha.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
            if (!puxando) MostrarPosicao(pos);
            string id = p.Title + "|" + p.Artist;
            if (id != faixa)
            {
                Capa.ImageSource = null; barra.CorMusica = null;
                if (p.Thumbnail != null)
                {
                    using var r = await p.Thumbnail.OpenReadAsync();
                    using var ms = new MemoryStream();
                    await r.AsStreamForRead().CopyToAsync(ms);
                    ms.Position = 0;
                    var b = new BitmapImage();
                    b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.StreamSource = ms; b.EndInit();
                    Capa.ImageSource = b;
                    barra.CorMusica = Programas.CorPrincipal(b);
                    faixa = id; // sem capa ainda: tenta de novo na próxima leitura
                }
            }
        }
        catch (Exception) { midias = null; SemMusica(); } // o player pode fechar no meio da leitura
        finally { lendoMusica = false; }
        AtualizarIlha();
        leuUma = true;
    }

    void SemMusica()
    {
        sessao = null; faixa = tocando = null; Capa.ImageSource = null;
        Musica.Text = "Nada tocando";
        Artista.Text = "Abra o Spotify ou um vídeo no navegador";
        Controles.Visibility = Tempo.Visibility = Visibility.Collapsed;
        barra.CorMusica = null;
    }

    async void Comando(Func<GlobalSystemMediaTransportControlsSession, Windows.Foundation.IAsyncOperation<bool>> f)
    {
        if (sessao == null) return;
        try
        {
            await f(sessao);
            await Task.Delay(200); // o player demora um instante para contar a novidade
            await LerMusica();
        }
        catch (Exception) { }
    }

    GlobalSystemMediaTransportControlsSessionPlaybackControls Pode()
    {
        try { return sessao?.GetPlaybackInfo()?.Controls; } catch (Exception) { return null; }
    }

    /// <summary>Botões de música da barra: -1 volta, 0 toca ou pausa, 1 pula.</summary>
    public async void Musica_(int n)
    {
        if (sessao == null) await LerMusica();
        // Um som avisa quando o que está tocando não aceita o comando
        if (sessao == null || (n > 0 && Pode()?.IsNextEnabled != true)) { System.Media.SystemSounds.Exclamation.Play(); return; }
        if (n < 0) Anterior(null, null); else if (n > 0) Proxima(null, null); else TocarPausar(null, null);
    }
    void Anterior(object s, RoutedEventArgs e)
    {
        // Vídeo sozinho não tem anterior: volta para o começo
        if (Pode()?.IsPreviousEnabled == true) Comando(x => x.TrySkipPreviousAsync()); else IrPara(TimeSpan.Zero);
    }
    void Proxima(object s, RoutedEventArgs e) => Comando(x => x.TrySkipNextAsync());
    async void TocarPausar(object s, RoutedEventArgs e)
    {
        var x = sessao;
        if (x == null) return;
        try
        {
            var antes = x.GetPlaybackInfo().PlaybackStatus;
            await x.TryTogglePlayPauseAsync();
            for (int i = 0; i < 15 && x.GetPlaybackInfo().PlaybackStatus == antes; i++) await Task.Delay(100);
            if (x.GetPlaybackInfo().PlaybackStatus == antes) semResposta = DateTime.Now.AddSeconds(5);
            await LerMusica();
        }
        catch (Exception) { }
    }
    void Menos10_Click(object s, RoutedEventArgs e) => IrPara(posicao - TimeSpan.FromSeconds(10));
    void Mais10_Click(object s, RoutedEventArgs e) => IrPara(posicao + TimeSpan.FromSeconds(10));

    // ---------- minuto da música ----------
    TimeSpan posicao, duracao;
    TimeSpan? alvo;       // para onde pediu para ir; vale até o player confirmar
    DateTime pediuAlvo;
    bool puxando;
    string ultimo; // player que os botões controlam
    DateTime semResposta; // até quando mostrar o aviso

    void IrPara(TimeSpan p)
    {
        if (duracao <= TimeSpan.Zero || Pode()?.IsPlaybackPositionEnabled != true) return;
        p = p < TimeSpan.Zero ? TimeSpan.Zero : p > duracao ? duracao : p;
        alvo = p; pediuAlvo = DateTime.Now;
        MostrarPosicao(p);
        Comando(x => x.TryChangePlaybackPositionAsync(p.Ticks));
    }

    void MostrarPosicao(TimeSpan p)
    {
        static string Txt(TimeSpan x) => x.TotalHours >= 1 ? x.ToString(@"h\:mm\:ss") : $"{x.Minutes}:{x.Seconds:00}";
        posicao = p;
        bool tem = duracao > TimeSpan.Zero;
        Progresso.Value = tem ? Math.Clamp(p / duracao, 0, 1) : 0;
        Agora.Text = tem ? Txt(p) : ""; Fim.Text = tem ? Txt(duracao) : "";
    }

    internal void Puxar(double x)
    {
        const double meia = 7; // metade da bolinha
        MostrarPosicao(duracao * Math.Clamp((x - meia) / Math.Max(1, Linha.ActualWidth - 2 * meia), 0, 1));
    }

    void LinhaDesceu(object s, MouseButtonEventArgs e)
    {
        if (duracao <= TimeSpan.Zero || !Linha.CaptureMouse()) return;
        puxando = true;
        Puxar(e.GetPosition(Linha).X);
    }
    void LinhaMoveu(object s, MouseEventArgs e) { if (puxando) Puxar(e.GetPosition(Linha).X); }
    void LinhaSoltou(object s, MouseButtonEventArgs e)
    {
        if (!puxando) return;
        puxando = false;
        Linha.ReleaseMouseCapture();
        IrPara(posicao);
    }
    void LinhaPerdeu(object s, MouseEventArgs e) => puxando = false;

    void LerSom()
    {
        if (Vol.IsMouseCaptureWithin) return;
        var v = Volume.Ler();
        Som.Visibility = v == null ? Visibility.Collapsed : Visibility.Visible;
        if (v == null) return;
        mexendoSom = true;
        Vol.Value = v.Value.nivel;
        mexendoSom = false;
        VolTxt.Text = v.Value.mudo ? "mudo" : $"{v.Value.nivel:0}%";
        MudoBt.Content = v.Value.mudo ? "\uE74F" : "\uE767";
    }
    void VolMudou(object s, RoutedPropertyChangedEventArgs<double> e)
    {
        if (mexendoSom || VolTxt == null) return;
        Volume.Definir(Vol.Value);
        VolTxt.Text = $"{Vol.Value:0}%";
    }
    void Mudo_Click(object s, RoutedEventArgs e) { if (Volume.Ler() is { } v) { Volume.Mudo(!v.mudo); LerSom(); } }

    // ---------- cronômetro e timer ----------
    void TextoCrono() => Crono.Text = crono.Elapsed.ToString(crono.Elapsed.TotalHours >= 1 ? @"h\:mm\:ss" : @"mm\:ss\.f");
    void Crono_Click(object s, RoutedEventArgs e)
    {
        if (crono.IsRunning) { crono.Stop(); rapido.Stop(); } else { crono.Start(); rapido.Start(); }
        CronoBt.Content = crono.IsRunning ? "Pausar" : "Continuar";
        TextoCrono();
    }
    void CronoZerar(object s, RoutedEventArgs e) { crono.Reset(); rapido.Stop(); CronoBt.Content = "Cronômetro"; TextoCrono(); }

    void TextoTimer()
    {
        var t = fimTimer is DateTime f ? TimeSpan.FromSeconds(Math.Ceiling((f - DateTime.Now).TotalSeconds)) : TimeSpan.FromMinutes(minutos);
        TimerTxt.Text = $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";
        TimerBt.Content = fimTimer != null ? "Parar" : "Timer";
    }
    void MudarTimer(int m)
    {
        if (fimTimer is DateTime f) { var n = f.AddMinutes(m); if (n > DateTime.Now) fimTimer = n; }
        else minutos = Math.Clamp(minutos + m, 1, 600);
        TextoTimer();
    }
    void TimerMenos(object s, RoutedEventArgs e) => MudarTimer(-1);
    void TimerMais(object s, RoutedEventArgs e) => MudarTimer(1);
    void TimerMais10(object s, RoutedEventArgs e) => MudarTimer(10);
    void Timer_Click(object s, RoutedEventArgs e) { fimTimer = fimTimer == null ? DateTime.Now.AddMinutes(minutos) : null; TextoTimer(); }

    void Avisar(string texto, Action aoAdiar)
    {
        if (Aviso.Visibility != Visibility.Visible) adiar = null;
        adiar += aoAdiar;
        AdiarBt.Visibility = adiar == null ? Visibility.Collapsed : Visibility.Visible;
        AvisoTxt.Text = Aviso.Visibility == Visibility.Visible ? AvisoTxt.Text + "\n" + texto : texto;
        Aviso.Visibility = Visibility.Visible;
        Animar();
        try { new SoundPlayer(@"C:\Windows\Media\Alarm01.wav").Play(); } catch (Exception) { SystemSounds.Exclamation.Play(); }
    }
    public void FecharAviso() { Aviso.Visibility = Visibility.Collapsed; aberto = false; Animar(); }
    void AvisoOk(object s, RoutedEventArgs e) => FecharAviso();
    void Adiar(object s, RoutedEventArgs e) { adiar?.Invoke(); TextoTimer(); FecharAviso(); }

    // ---------- notas ----------
    void NotaMudou(object s, TextChangedEventArgs e) { cfg.Nota = NotaTxt.Text; salvar.Stop(); salvar.Start(); }
    void NovaTecla(object s, KeyEventArgs e) { if (e.Key == Key.Enter) Adicionar(s, e); }

    void Adicionar(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NovaTxt.Text)) return;
        DateTime? quando = null;
        if (NovaHora.Text.Trim() is { Length: > 0 } h)
        {
            if (!TimeSpan.TryParseExact(h, new[] { @"h\:mm", @"hh\:mm" }, null, out var hora))
            {
                Dica.Text = "Escreva a hora assim: 18:30";
                return;
            }
            quando = DateTime.Today + hora;
            if (quando <= DateTime.Now) quando = quando.Value.AddDays(1);
        }
        cfg.Tarefas.Add(new Tarefa { Texto = NovaTxt.Text.Trim(), Quando = quando });
        NovaTxt.Text = NovaHora.Text = "";
        cfg.Salvar(); MontarTarefas(); NovaTxt.Focus();
    }

    void MontarTarefas()
    {
        Dica.Text = "Coloque a hora se quiser um aviso";
        Lista.Children.Clear();
        foreach (var t in cfg.Tarefas)
        {
            var d = new DockPanel();
            var x = new Button { Content = "✕", Padding = new Thickness(6, 1, 6, 1), Background = Brushes.Transparent, ToolTip = "Apagar" };
            x.Click += (_, _) => { cfg.Tarefas.Remove(t); cfg.Salvar(); MontarTarefas(); };
            DockPanel.SetDock(x, System.Windows.Controls.Dock.Right);
            d.Children.Add(x);
            var txt = new TextBlock
            {
                Text = t.Texto + (t.Quando is DateTime q ? $"  ⏰ {(q.Date == DateTime.Today ? q.ToString("HH:mm") : q.ToString("dd/MM HH:mm"))}" : ""),
                TextWrapping = TextWrapping.Wrap, Opacity = t.Feita ? 0.5 : 1,
                TextDecorations = t.Feita ? TextDecorations.Strikethrough : null
            };
            var c = new CheckBox { Style = (Style)FindResource("Feita"), Content = txt, IsChecked = t.Feita };
            c.Click += (_, _) => { t.Feita = c.IsChecked == true; cfg.Salvar(); MontarTarefas(); };
            d.Children.Add(c);
            Lista.Children.Add(d);
        }
    }

    // ---------- atalhos ----------
    void MontarAtalhos()
    {
        Atalhos.Children.Clear();
        foreach (var a in cfg.Atalhos)
        {
            var s = new StackPanel { Width = 66 };
            var img = Programas.Icone(a.Alvo);
            s.Children.Add(img != null
                ? new Image { Source = img, Width = 28, Height = 28 }
                : new TextBlock { Text = a.Nome[..1], FontSize = 20, Height = 28, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center });
            s.Children.Add(new TextBlock { Text = a.Nome, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 0) });
            var b = new Button { Content = s, Padding = new Thickness(4, 6, 4, 6), Margin = new Thickness(0, 0, 6, 6), Background = (Brush)FindResource("Caixa"), ToolTip = a.Nome + " (botão direito remove)" };
            b.Click += (_, _) =>
            {
                try { Process.Start(new ProcessStartInfo(a.Alvo) { UseShellExecute = true }); Fechar(); }
                catch (Exception) { b.ToolTip = "Não consegui abrir: " + a.Alvo; SystemSounds.Exclamation.Play(); }
            };
            b.MouseRightButtonUp += (_, _) => { cfg.Atalhos.Remove(a); cfg.Salvar(); MontarAtalhos(); };
            Atalhos.Children.Add(b);
        }
        var mais = new Button { Content = "+", FontSize = 20, Width = 50, Height = 58, Margin = new Thickness(0, 0, 6, 6), ToolTip = "Escolher um programa (ou arraste para cá)" };
        mais.Click += (_, _) => { Fechar(); new Escolher(NovoAtalho).Show(); };
        Atalhos.Children.Add(mais);
    }

    void NovoAtalho(string nome, string alvo)
    {
        cfg.Atalhos.Add(new Atalho { Nome = string.IsNullOrEmpty(nome) ? alvo : nome, Alvo = alvo });
        cfg.Salvar(); MontarAtalhos();
    }

    void Soltou(object s, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] l) foreach (var a in l) NovoAtalho(Path.GetFileNameWithoutExtension(a), a);
    }

    // ---------- sistema ----------
    void LerSistema()
    {
        GetSystemTimes(out ulong ocioso, out ulong kernel, out ulong usuario);
        ulong total = kernel + usuario;
        if (totalAntes != 0 && total > totalAntes) Medir(0, 100 - 100.0 * (ocioso - ociosoAntes) / (total - totalAntes));
        ociosoAntes = ocioso; totalAntes = total;
        var m = new MEM { tam = (uint)Marshal.SizeOf<MEM>() };
        if (GlobalMemoryStatusEx(ref m)) Medir(1, m.carga);
        var b = System.Windows.Forms.SystemInformation.PowerStatus;
        if (b.BatteryLifePercent <= 1)
        {
            Medir(2, b.BatteryLifePercent * 100);
            if (b.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Online) medidas[2].Text += " ⚡";
        }
        else medidas[2].Text = "Sem";
        var c = new DriveInfo("C");
        Medir(3, 100 - 100.0 * c.TotalFreeSpace / c.TotalSize);
    }
    void Medir(int i, double v) { v = Math.Clamp(v, 0, 100); medidas[i].Text = $"{v:0}%"; barras[i].Value = v; }

    [StructLayout(LayoutKind.Sequential)] struct MEM { public uint tam, carga; public ulong a, b, c, d, e, f, g; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong o, out ulong k, out ulong u);
}
