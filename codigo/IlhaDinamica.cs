using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Energia = System.Windows.Forms.PowerLineStatus;

namespace MinhaBarra;

/// <summary>O notch no formato de ilha: solta do topo, muda de tamanho sozinha conforme o que está acontecendo.</summary>
public partial class Notch
{
    readonly DispatcherTimer ouvido = new() { Interval = TimeSpan.FromMilliseconds(300) };
    readonly DispatcherTimer ondas = new() { Interval = TimeSpan.FromMilliseconds(110) };
    readonly DispatcherTimer fimRapido = new();
    readonly ScaleTransform[] onda = new ScaleTransform[4];
    readonly SolidColorBrush corOnda = new(Colors.White);
    (double w, double h)? rapido_; // tamanho do aviso rápido em exibição
    (double nivel, bool mudo)? volAntes;
    Energia? luzAntes;
    string musicaAntes;
    bool leuUma, ocupadaAntes;

    bool EhIlha => cfg.NotchEstilo == "ilha";
    /// <summary>Tem algo acontecendo para mostrar dos lados da hora.</summary>
    bool Ocupada => tocando != null || fimTimer != null || crono.IsRunning;
    double LarguraIlha => Ocupada ? cfg.IlhaLargura : Math.Max(96, cfg.IlhaLargura * 0.48);

    void PrepararIlha()
    {
        for (int i = 0; i < 4; i++) onda[i] = new ScaleTransform(1, 0.3);
        foreach (var p in new[] { OndasMini, OndasRapido })
            for (int i = 0; i < 4; i++)
                p.Children.Add(new Rectangle { Width = 3, Height = 16, RadiusX = 1.5, RadiusY = 1.5, Margin = new Thickness(1, 0, 1, 0), Fill = corOnda, RenderTransform = onda[i], RenderTransformOrigin = new Point(0.5, 0.5) });
        ouvido.Tick += (_, _) => Ouvir();
        ondas.Tick += (_, _) => { foreach (var o in onda) o.ScaleY += (0.25 + Random.Shared.NextDouble() * 0.75 - o.ScaleY) * 0.6; };
        fimRapido.Tick += (_, _) => { fimRapido.Stop(); rapido_ = null; Animar(); };
    }

    void FormatoIlha()
    {
        Ilha.BorderThickness = new Thickness(EhIlha ? 1 : 0); // para aparecer também em fundo preto
        Ilha.BorderBrush = new SolidColorBrush(Color.FromArgb(38, 255, 255, 255));
        MiniIlha.Height = cfg.IlhaAltura - 2;
        CapaMini.Width = CapaMini.Height = Math.Max(14, cfg.IlhaAltura - 12);
        bool ouve = EhIlha && (cfg.IlhaAvisoVolume || cfg.IlhaAvisoCarregador);
        if (ouve == ouvido.IsEnabled) { AtualizarIlha(); return; }
        volAntes = null; luzAntes = null;
        if (ouve) ouvido.Start(); else { ouvido.Stop(); if (!EhIlha) { fimRapido.Stop(); rapido_ = null; } }
        AtualizarIlha();
    }

    /// <summary>Põe na ilha o que está acontecendo agora.</summary>
    void AtualizarIlha()
    {
        if (!EhIlha) { ondas.Stop(); return; }
        HoraIlha.Text = MiniHora.Text;
        CapaMiniImg.ImageSource = CapaRapidoImg.ImageSource = Capa.ImageSource;
        CapaMini.Visibility = Ocupada ? Visibility.Visible : Visibility.Collapsed;
        SimboloMini.Text = tocando != null ? "♪" : "⏱";
        bool conta = fimTimer != null || crono.IsRunning;
        ContaMini.Text = fimTimer != null ? TimerTxt.Text : crono.IsRunning ? crono.Elapsed.ToString(@"mm\:ss") : "";
        ContaMini.Visibility = conta ? Visibility.Visible : Visibility.Collapsed;
        OndasMini.Visibility = tocando != null && !conta ? Visibility.Visible : Visibility.Collapsed;
        var c = barra.CorMusica ?? Barra.LerCor(cfg.Destaque);
        // Clareia cores escuras, que sumiriam no fundo preto
        double claro = Math.Max(c.R, Math.Max(c.G, c.B)), k = claro < 1 ? 0 : Math.Max(1, 210 / claro);
        c = k == 0 ? Colors.White : Color.FromRgb((byte)Math.Min(255, c.R * k), (byte)Math.Min(255, c.G * k), (byte)Math.Min(255, c.B * k));
        if (corOnda.Color != c) corOnda.Color = c;

        if (cfg.IlhaAvisoMusica && leuUma && tocando != null && tocando != musicaAntes) Rapido("♪", Musica.Text, Artista.Text, null, 320, 60, 3, true);
        if (tocando != null) musicaAntes = tocando; // pausar e voltar na mesma música não avisa de novo

        // As ondas só se mexem quando dá para ver
        bool mexe = tocando != null && Ilha.IsVisible && !aberto && (!fino || rapido_ != null);
        if (mexe != ondas.IsEnabled) { if (mexe) ondas.Start(); else ondas.Stop(); }
        if (ocupadaAntes != Ocupada) { ocupadaAntes = Ocupada; Animar(); }
    }

    /// <summary>Repara em volume e carregador, para avisar na hora.</summary>
    void Ouvir()
    {
        var v = Volume.Ler();
        if (cfg.IlhaAvisoVolume && v is (double n, bool m) && volAntes is (double na, bool ma) && (Math.Abs(n - na) > 0.4 || m != ma))
            Rapido(m || n < 0.5 ? "\uE74F" : n < 34 ? "\uE993" : n < 67 ? "\uE994" : "\uE767", null, m ? "mudo" : $"{n:0}%", m ? 0 : n, 250, 40, 1.6);
        if (v != null) volAntes = v;

        var e = System.Windows.Forms.SystemInformation.PowerStatus;
        if (cfg.IlhaAvisoCarregador && luzAntes is Energia l && l != e.PowerLineStatus && e.BatteryLifePercent <= 1)
            Rapido(e.PowerLineStatus == Energia.Online ? "\uE945" : "\uE83F", e.PowerLineStatus == Energia.Online ? "Carregando" : "Na bateria", $"{e.BatteryLifePercent * 100:0}%", null, 220, 40, 2.5);
        luzAntes = e.PowerLineStatus;
    }

    /// <summary>A ilha cresce por um instante, mostra o aviso e volta.</summary>
    void Rapido(string simbolo, string titulo, string texto, double? nivel, double w, double h, double segundos, bool musica = false)
    {
        if (!EhIlha || aberto || Aviso.Visibility == Visibility.Visible || !Ilha.IsVisible) return;
        RapidoSimbolo.Text = simbolo; RapidoSimbolo.Visibility = RapidoTexto.Visibility = musica ? Visibility.Collapsed : Visibility.Visible;
        CapaRapido.Visibility = OndasRapido.Visibility = musica ? Visibility.Visible : Visibility.Collapsed;
        RapidoTitulo.Text = titulo ?? ""; RapidoTitulo.Visibility = titulo == null ? Visibility.Collapsed : Visibility.Visible;
        RapidoArtista.Text = musica ? texto : ""; RapidoArtista.Visibility = musica && texto?.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        RapidoTexto.Text = musica ? "" : texto;
        RapidoNivel.Visibility = nivel == null ? Visibility.Collapsed : Visibility.Visible;
        RapidoNivel.Value = nivel ?? 0;
        PainelRapido.Width = w - 2; PainelRapido.Height = h - 2;
        rapido_ = (w, h);
        fimRapido.Stop(); fimRapido.Interval = TimeSpan.FromSeconds(segundos * Math.Clamp(cfg.IlhaTempo, 50, 300) / 100); fimRapido.Start();
        Animar();
    }
}
