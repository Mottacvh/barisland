using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace BarIsland;

public partial class Painel : Window
{
    readonly Config cfg;
    readonly Barra barra;
    readonly Notch notch;
    readonly Action<bool> ligarDock;
    readonly Action mudouDock;
    Action pagina;

    DockCfg D => cfg.Dock;

    public Painel(Config c, Barra b, Notch n, Action<bool> ligar, Action mudou)
    {
        cfg = c; barra = b; notch = n; ligarDock = ligar; mudouDock = mudou;
        InitializeComponent();
        App.Legivel(this);
        SourceInitialized += (_, _) => BarraEscura(this);
        foreach (var (nome, icone, pag) in new (string, string, Action)[]
        {
            ("Início", "\uE80F", Inicio), ("Tamanho e cantos", "\uE740", Formato), ("Posição", "\uE7C2", Posicao), ("Cores", "\uE790", Cores), ("Itens da barra", "\uE71D", Itens),
            ("Efeitos", "\uE945", Efeitos),
            ("Notch", "\uE7F4", PagNotch), ("Ilha dinâmica", "\uE9A1", PagIlha), ("Barra do Windows", "\uE770", Original), ("Geral", "\uE713", Geral)
        })
        {
            var r = new RadioButton { Content = nome, Tag = icone, Style = (Style)FindResource("Menu"), GroupName = "abas" };
            r.Checked += (_, _) => { pagina = pag; Redesenhar(); Rolagem.ScrollToTop(); };
            Abas.Children.Add(r);
        }
        Ir(0);
    }

    public void Ir(int i) => ((RadioButton)Abas.Children[i]).IsChecked = true;
    public void Redesenhar() { Pagina.Children.Clear(); pagina(); }

    // ---------- páginas ----------
    void Inicio()
    {
        Titulo("Início", "Escolha um estilo pronto e depois ajuste do seu jeito.");
        ConviteInicio();
        Chave(Cartao(), "Usar a barra nova", "Fica no lugar da barra do Windows. Desligue para voltar à original.", D.Ativa, v => { ligarDock(v); Redesenhar(); });

        var estilos = Cartao("Estilos da barra");
        var g = Linha(estilos);
        void E(string nome, string borda, int tam, int canto, int margem, int espaco, bool inteira, Action<DockCfg> mais = null, string cor = null) => Estilo(g, nome, borda, tam, canto, margem, espaco, inteira, mais, cor);
        E("Ilha", "baixo", 44, 70, 10, 6, false);
        E("Cápsula", "baixo", 38, 100, 8, 2, false);
        E("Clássica", "baixo", 40, 0, 0, 4, true);
        E("Lateral", "esquerda", 44, 70, 10, 6, false);
        E("Topo", "cima", 34, 55, 6, 4, true);
        E("Maçã", "baixo", 50, 60, 8, 4, false, d => { d.Onda = true; d.ZoomForca = 45; d.Fundo = 60; d.Clique = "pular"; d.Aura = "sombra"; }, "#94A3B8");
        E("Neon", "baixo", 44, 100, 16, 6, false, d => { d.Aura = "neon"; d.AuraForca = 80; d.AuraCor = "#D946EF"; d.ContornoPx = 2; d.ContornoCor = "#D946EF"; d.Fundo = 95; d.Clique = "pulsar"; }, "#D946EF");
        E("Cristal", "baixo", 44, 80, 12, 8, false, d => { d.Fundo = 30; d.Luz = true; d.Entrada = "sumir"; d.Aura = "sombra"; d.AuraForca = 30; }, "#67E8F9");
        E("Festa", "baixo", 46, 100, 14, 6, false, d => { d.ContornoGira = true; d.ContornoPx = 3; d.Clique = "confete"; d.Entrada = "crescer"; d.Onda = true; }, "#FACC15");
        E("Leve", "baixo", 32, 50, 4, 10, false, d => { d.Fundo = 0; d.ContornoPx = 0; d.Marca = "linha"; d.Entrada = "sumir"; }, "#A1A1AA");
        if (antes != null) Botao(Linha(estilos), "Desfazer a última troca", () => { var v = antes; antes = null; cfg.UsarEstilo(v); App.Destacar(cfg.Destaque); barra.Aplicar(); Mudou(); Redesenhar(); });

        if (D.Ativa)
        {
            var r = Cartao("Ajuste rápido");
            Regua(r, "Arredondamento", 0, 100, "%", D.Arredondar ?? 70, v => { D.Arredondar = (int)v; D.CantosSeparados = false; });
            Regua(r, "Tamanho", 24, 80, "px", D.Tamanho, v => D.Tamanho = (int)v);
            Regua(r, "Fundo (0% fica transparente)", 0, 100, "%", D.Fundo, v => D.Fundo = (int)v);
        }

        var meus = Cartao("Meus estilos");
        meus.Children.Add(new TextBlock { Text = "Guarda a forma e as cores de agora, para voltar a elas com um clique.", Foreground = Suave, TextWrapping = TextWrapping.Wrap });
        var ml = Linha(meus);
        foreach (var e in cfg.Estilos)
        {
            Botao(ml, e.Nome, () => { antes = cfg.TirarEstilo("antes"); cfg.UsarEstilo(e); App.Destacar(cfg.Destaque); barra.Aplicar(); Mudou(); Redesenhar(); }, e.Destaque);
            var x = (Button)ml.Children[^1];
            x.Margin = new Thickness(0, 0, 2, 8);
            Mini(ml, "\uE711", "Apagar estilo " + e.Nome, true, () => { cfg.Estilos.Remove(e); cfg.Salvar(); Redesenhar(); });
            ((Button)ml.Children[^1]).Margin = new Thickness(0, 0, 12, 8);
        }
        var novo = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        var caixaNome = new TextBox { Tag = "Nome do estilo", MaxLength = 24 };
        AutomationProperties.SetName(caixaNome, "Nome do estilo");
        var salvar = new Button { Content = "Salvar estilo atual", Margin = new Thickness(8, 0, 0, 0) };
        salvar.SetResourceReference(BackgroundProperty, "Destaque");
        salvar.Click += (_, _) =>
        {
            string n = caixaNome.Text.Trim();
            cfg.GuardarEstilo(cfg.TirarEstilo(n.Length > 0 ? n : "Estilo " + (cfg.Estilos.Count + 1)));
            Redesenhar();
        };
        DockPanel.SetDock(salvar, System.Windows.Controls.Dock.Right);
        novo.Children.Add(salvar); novo.Children.Add(caixaNome);
        meus.Children.Add(novo);
        var arq = Linha(meus);
        const string filtro = "Estilo do BarIsland|*.barisland;*.minhabarra";
        Botao(arq, "Exportar para arquivo", () =>
        {
            var d = new SaveFileDialog { Filter = filtro, FileName = caixaNome.Text.Trim().Length > 0 ? caixaNome.Text.Trim() : "Meu estilo" };
            if (d.ShowDialog(this) != true) return;
            try { Config.Exportar(cfg.TirarEstilo(System.IO.Path.GetFileNameWithoutExtension(d.FileName)), d.FileName); }
            catch (Exception x) when (x is System.IO.IOException or UnauthorizedAccessException) { MessageBox.Show(this, "Não consegui salvar nesse lugar.", "BarIsland"); }
        });
        Botao(arq, "Importar de arquivo", () =>
        {
            var d = new OpenFileDialog { Filter = filtro };
            if (d.ShowDialog(this) != true) return;
            try { cfg.GuardarEstilo(Config.Importar(d.FileName)); Redesenhar(); }
            catch (Exception) { MessageBox.Show(this, "Esse arquivo não é um estilo do BarIsland.", "BarIsland"); }
        });

        var temas = Linha(Cartao("Temas de cor"));
        foreach (var (nome, modo, cor, opac, fundo, destaque) in new[]
        {
            ("Original", "padrao", cfg.Cor, 100, 88, "#7C3AED"), ("Vidro", "padrao", cfg.Cor, 75, 45, "#0E7490"),
            ("Noite", "cor", "#000000", 100, 100, "#4F46E5"), ("Oceano", "cor", "#0369A1", 90, 90, "#0369A1"),
            ("Floresta", "cor", "#166534", 95, 90, "#15803D"), ("Pôr do sol", "cor", "#EA580C", 95, 90, "#C2410C"),
            ("Festa", "arcoiris", cfg.Cor, 100, 90, "#BE185D"), ("Música", "musica", cfg.Cor, 100, 90, "#7C3AED")
        })
            Botao(temas, nome, () =>
            {
                cfg.ModoCor = modo; cfg.Cor = cor; cfg.Opacidade = opac; D.Fundo = fundo; cfg.Destaque = destaque;
                App.Destacar(destaque); barra.Aplicar(); cfg.Salvar(); Redesenhar();
            }, destaque);
    }

    Estilo antes; // para desfazer a última troca

    void Estilo(Panel p, string nome, string borda, int tam, int canto, int margem, int espaco, bool inteira, Action<DockCfg> mais, string cor)
    {
        // Miniatura da tela com a barra no lugar
        bool vert = borda is "esquerda" or "direita";
        var mini = new Border { CornerRadius = new CornerRadius(tam / 10.0 * canto / 100), Margin = new Thickness(margem / 2.5) };
        if (cor != null) mini.Background = Cor(cor); else mini.SetResourceReference(Border.BackgroundProperty, "Destaque");
        double esp = tam / 5.0, comp = inteira ? double.NaN : vert ? 34 : 58;
        mini.Width = vert ? esp : comp; mini.Height = vert ? comp : esp;
        mini.HorizontalAlignment = borda == "esquerda" ? HorizontalAlignment.Left : inteira ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
        mini.VerticalAlignment = borda == "baixo" ? VerticalAlignment.Bottom : borda == "cima" ? VerticalAlignment.Top : VerticalAlignment.Center;
        var s = new StackPanel();
        s.Children.Add(new Border { Width = 86, Height = 54, CornerRadius = new CornerRadius(6), Background = Cor("#3A3A46"), Child = mini });
        s.Children.Add(new TextBlock { Text = nome, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 7, 0, 0) });
        var b = new Button { Content = s, Padding = new Thickness(9), Margin = new Thickness(0, 0, 8, 8), Background = Cor("#26262E") };
        AutomationProperties.SetName(b, "Estilo " + nome);
        b.Click += (_, _) =>
        {
            antes = cfg.TirarEstilo("antes");
            D.Limpar();
            D.Borda = borda; D.Lugar = 50; D.Tamanho = tam; D.Arredondar = canto; D.CantosSeparados = false; D.Margem = margem; D.Espaco = espaco; D.Inteira = inteira;
            mais?.Invoke(D);
            if (D.Ativa) Mudou(); else ligarDock(true);
            Redesenhar();
        };
        p.Children.Add(b);
    }

    void Formato()
    {
        Titulo("Tamanho e cantos", "A barra muda na hora. Arraste o controle, use − e + ou digite o número.");
        PedirBarra();
        var c = Cartao("Arredondamento");
        if (!D.CantosSeparados) Regua(c, "Cantos da barra", 0, 100, "%", D.Arredondar ?? 70, v => D.Arredondar = (int)v);
        else
        {
            var nomes = new[] { "Em cima, à esquerda", "Em cima, à direita", "Embaixo, à direita", "Embaixo, à esquerda" };
            foreach (int i in new[] { 0, 1, 3, 2 }) Regua(c, nomes[i], 0, 100, "%", D.Cantos[i], v => D.Cantos[i] = (int)v);
        }
        Chave(c, "Escolher cada canto separado", null, D.CantosSeparados, v =>
        {
            D.CantosSeparados = v;
            if (v) D.Cantos = Enumerable.Repeat(D.Arredondar ?? 70, 4).ToArray();
            Mudou(); Redesenhar();
        });
        Regua(c, "Cantos dos ícones", 0, 100, "%", D.IconeCanto, v => D.IconeCanto = (int)v);

        c = Cartao("Tamanho");
        Regua(c, "Tamanho da barra", 24, 80, "px", D.Tamanho, v => D.Tamanho = (int)v);
        Regua(c, "Tamanho dos ícones dentro dela", 40, 100, "%", D.Icone, v => D.Icone = (int)v);
        Regua(c, "Espaço entre os ícones", 0, 30, "px", D.Espaco, v => D.Espaco = (int)v);
        Regua(c, "Folga em volta dos ícones", 0, 30, "px", D.Folga, v => D.Folga = (int)v);

        c = Cartao("Contorno");
        Regua(c, "Grossura", 0, 6, "px", D.ContornoPx, v => D.ContornoPx = (int)v);
        var l = Linha(c, "Cor do contorno");
        Botao(l, "Suave", () => { D.ContornoCor = ""; Mudou(); });
        Paleta(l, () => D.ContornoCor, v => { D.ContornoCor = v; if (D.ContornoPx == 0) D.ContornoPx = 2; Mudou(); Redesenhar(); }, v => { D.ContornoCor = v; if (D.ContornoPx == 0) D.ContornoPx = 2; mudouDock(); });
    }

    void Posicao()
    {
        Titulo("Posição", "Você também pode arrastar a barra pelas pontas ou pelos espaços vazios.");
        PedirBarra();
        var pos = Cartao("Lugar na tela");
        var linha = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 8) };
        pos.Children.Add(linha);
        var tela = new Grid { Width = 190, Height = 112, Margin = new Thickness(0, 0, 24, 0) };
        tela.Children.Add(new Border { Background = Cor("#2B2B34"), CornerRadius = new CornerRadius(8) });
        foreach (var (nome, borda, h, v) in new[]
        {
            ("Em cima", "cima", HorizontalAlignment.Center, VerticalAlignment.Top), ("Embaixo", "baixo", HorizontalAlignment.Center, VerticalAlignment.Bottom),
            ("Na esquerda", "esquerda", HorizontalAlignment.Left, VerticalAlignment.Center), ("Na direita", "direita", HorizontalAlignment.Right, VerticalAlignment.Center)
        })
        {
            bool vert = borda is "esquerda" or "direita";
            var b = new Button { Width = vert ? 16 : 100, Height = vert ? 60 : 16, Padding = new Thickness(0), Margin = new Thickness(6), HorizontalAlignment = h, VerticalAlignment = v, ToolTip = nome, Background = Cor("#55555F") };
            if (D.Borda == borda) b.SetResourceReference(BackgroundProperty, "Destaque");
            AutomationProperties.SetName(b, nome);
            b.Click += (_, _) => { D.Borda = borda; Mudou(); Redesenhar(); };
            tela.Children.Add(b);
        }
        linha.Children.Add(tela);
        linha.Children.Add(new TextBlock { Text = "Clique no lado da tela\nonde a barra deve ficar.", Foreground = Suave, VerticalAlignment = VerticalAlignment.Center });
        Regua(pos, "Deslocar ao longo da borda", 0, 100, "%", D.Lugar, v => D.Lugar = v);
        Regua(pos, "Distância da borda", 0, 60, "px", D.Margem, v => D.Margem = (int)v);
        Chave(pos, "Ocupar a borda inteira", null, D.Inteira, v => { D.Inteira = v; Mudou(); });
    }

    void Efeitos()
    {
        Titulo("Efeitos", "Passe o mouse e clique na barra para ver.");
        PedirBarra();
        var c = Cartao("Ícones");
        Escolha(c, "Com o mouse em cima", !D.Zoom ? "nada" : D.Onda ? "onda" : "icone", v => { D.Zoom = v != "nada"; D.Onda = v == "onda"; Mudou(); }, ("Nada", "nada"), ("Cresce", "icone"), ("Onda", "onda"));
        Regua(c, "Quanto crescem", 5, 100, "%", D.ZoomForca, v => D.ZoomForca = (int)v);
        Escolha(c, "Ao clicar", D.Clique, v => { D.Clique = v; Mudou(); }, ("Nada", "nenhum"), ("Pular", "pular"), ("Pulsar", "pulsar"), ("Girar", "girar"), ("Confete", "confete"));

        c = Cartao("Em volta da barra");
        Escolha(c, null, D.Aura, v => { D.Aura = v; Mudou(); Redesenhar(); }, ("Nada", "nenhuma"), ("Sombra", "sombra"), ("Neon", "neon"));
        if (D.Aura != "nenhuma") Regua(c, "Força", 5, 100, "%", D.AuraForca, v => D.AuraForca = (int)v);
        if (D.Aura == "neon")
        {
            var l = Linha(c, "Cor do neon");
            Botao(l, "Cor de destaque", () => { D.AuraCor = ""; Mudou(); });
            Paleta(l, () => D.AuraCor, v => { D.AuraCor = v; Mudou(); }, v => { D.AuraCor = v; mudouDock(); });
        }

        c = Cartao("Na barra");
        Chave(c, "Reflexo de luz", "Um brilho passa pela barra de tempos em tempos.", D.Luz, v => { D.Luz = v; Mudou(); });
        Chave(c, "Contorno arco-íris girando", "Fica sempre em movimento, então gasta um pouco mais de bateria.", D.ContornoGira, v => { D.ContornoGira = v; if (v && D.ContornoPx < 2) D.ContornoPx = 2; Mudou(); });

        c = Cartao("Aparecer e sumir");
        Escolha(c, null, D.Entrada, v => { D.Entrada = v; Mudou(); }, ("Deslizar", "deslizar"), ("Sumir aos poucos", "sumir"), ("Encolher", "crescer"));
        Regua(c, "Duração", 50, 1000, "ms", D.Velocidade, v => D.Velocidade = (int)v, 50);
        Chave(c, "Ocultar a barra sozinha", "Ela aparece quando você encosta o mouse na borda. Com este painel em uso, fica sempre à mostra.", D.AutoOcultar, v => { D.AutoOcultar = v; Mudou(); });
        Regua(c, "Tempo até se esconder", 100, 3000, "ms", D.Demora, v => D.Demora = (int)v, 100);
    }

    /// <summary>Cores prontas mais o seletor completo.</summary>
    void Paleta(Panel l, Func<string> atual, Action<string> usar, Action<string> ver)
    {
        foreach (var cor in new[] { "#7C3AED", "#2563EB", "#0891B2", "#16A34A", "#EAB308", "#EA580C", "#DC2626", "#DB2777", "#FFFFFF", "#000000" }) Bolinha(l, cor, () => usar(cor));
        Botao(l, "Mais cores", () => PedirCor(atual(), ver, usar));
    }

    /// <summary>Abre a janela de cor. A barra muda ao vivo; se cancelar, volta como estava.</summary>
    void PedirCor(string atual, Action<string> ver, Action<string> usar)
    {
        var antes = cfg.TirarEstilo("antes");
        string ilha = cfg.IlhaCor, not = cfg.NotchCor;
        var d = new EscolherCor(EscolherCor.Codigo(atual) ?? cfg.Destaque, cfg.CoresRecentes, ver) { Owner = this };
        if (d.ShowDialog() == true)
        {
            cfg.CoresRecentes.Remove(d.Cor);
            cfg.CoresRecentes.Insert(0, d.Cor);
            if (cfg.CoresRecentes.Count > 9) cfg.CoresRecentes.RemoveRange(9, cfg.CoresRecentes.Count - 9);
            usar(d.Cor);
            cfg.Salvar();
            return;
        }
        cfg.UsarEstilo(antes);
        cfg.IlhaCor = ilha; cfg.NotchCor = not;
        App.Destacar(cfg.Destaque); barra.Aplicar(); notch.Formato(); Mudou();
    }

    void Cores()
    {
        Titulo("Cores", "A cor vale para a barra nova e para a do Windows.");
        var c = Cartao("Cor da barra");
        Escolha(c, null, cfg.ModoCor, m => { cfg.ModoCor = m; barra.Aplicar(); cfg.Salvar(); Redesenhar(); },
            ("Padrão", "padrao"), ("Cor fixa", "cor"), ("Degradê", "degrade"), ("Arco-íris", "arcoiris"), ("Horário", "horario"), ("Capa da música", "musica"));
        bool deg = cfg.ModoCor == "degrade";
        void Usar() { if (cfg.ModoCor != "degrade") cfg.ModoCor = "cor"; barra.Aplicar(); cfg.Salvar(); Redesenhar(); }
        Paleta(Linha(c, deg ? "Primeira cor" : "Cor fixa"), () => cfg.Cor, v => { cfg.Cor = v; Usar(); }, v => { cfg.Cor = v; if (cfg.ModoCor != "degrade") cfg.ModoCor = "cor"; barra.Aplicar(); });
        if (deg)
        {
            Paleta(Linha(c, "Segunda cor"), () => cfg.Cor2, v => { cfg.Cor2 = v; Usar(); }, v => { cfg.Cor2 = v; barra.Aplicar(); });
            c.Children.Add(new TextBlock { Text = "O degradê aparece na barra nova. A do Windows usa só a primeira cor.", FontSize = 12, Foreground = Suave });
        }
        var t = Cartao("Transparência");
        if (D.Ativa) Regua(t, "Fundo da barra nova (os ícones não mudam)", 0, 100, "%", D.Fundo, v => D.Fundo = (int)v);
        else Regua(t, "Barra do Windows (clareia os ícones também)", 20, 100, "%", cfg.Opacidade, v => { cfg.Opacidade = (int)v; barra.Aplicar(); });
        if (D.Ativa)
        {
            Chave(t, "Cor viva", "Usa a cor escolhida sem escurecer.", D.CorViva, v => { D.CorViva = v; Mudou(); });
            Chave(t, "Texto e símbolos escuros", "Para barras de cor clara.", D.TextoEscuro, v => { D.TextoEscuro = v; Mudou(); });
        }
        Chave(t, "Voltar ao normal com janela maximizada", null, cfg.NormalMaximizada, v => { cfg.NormalMaximizada = v; barra.Aplicar(); cfg.Salvar(); });
        var b = Linha(Cartao("Cor dos botões e detalhes"));
        foreach (var cor in new[] { "#7C3AED", "#4F46E5", "#2563EB", "#0E7490", "#15803D", "#C2410C", "#DC2626", "#BE185D" })
            Bolinha(b, cor, () => { cfg.Destaque = cor; App.Destacar(cor); cfg.Salvar(); });
        Botao(b, "Mais cores", () => PedirCor(cfg.Destaque, v => { cfg.Destaque = v; App.Destacar(v); }, v => { cfg.Destaque = v; App.Destacar(v); Mudou(); }));
    }

    void Itens()
    {
        Titulo("Itens da barra", "O que aparece na barra nova.");
        PedirBarra();
        var c = Cartao("Mostrar");
        Chave(c, "Botão Iniciar", null, D.Iniciar, v => { D.Iniciar = v; Mudou(); });
        Escolha(c, "Desenho do botão Iniciar", D.IniciarEstilo, v => { D.IniciarEstilo = v; Mudou(); }, ("Quadrados", "quadrados"), ("Bolinhas", "bolinhas"), ("Casa", "casa"), ("Estrela", "estrela"), ("Coração", "coracao"), ("Raio", "raio"), ("Controle", "jogo"));
        Chave(c, "Pesquisa", null, D.Pesquisa, v => { D.Pesquisa = v; Mudou(); });
        Chave(c, "Visão de tarefas", null, D.BotaoTarefas, v => { D.BotaoTarefas = v; Mudou(); });
        Chave(c, "Lixeira", null, D.BotaoLixeira, v => { D.BotaoLixeira = v; Mudou(); });
        Chave(c, "Controles de música", null, D.BotaoMusica, v => { D.BotaoMusica = v; Mudou(); });
        Chave(c, "Mostrar a área de trabalho", null, D.BotaoMesa, v => { D.BotaoMesa = v; Mudou(); });
        Chave(c, "Miniaturas das janelas", "Aparecem ao parar o mouse em cima de um programa aberto.", D.Previa, v => { D.Previa = v; Mudou(); });
        Chave(c, "Som, bateria e ícones escondidos", null, D.Sistema, v => { D.Sistema = v; Mudou(); });
        Chave(c, "Relógio", null, D.Relogio, v => { D.Relogio = v; Mudou(); });
        Chave(c, "Segundos no relógio da barra", null, D.Segundos, v => { D.Segundos = v; Mudou(); });
        Chave(c, "Relógio de 12 horas", null, D.Hora12, v => { D.Hora12 = v; Mudou(); });
        Chave(c, "Data", null, D.Data, v => { D.Data = v; Mudou(); });
        Escolha(c, "Marca de programa aberto", D.Marca, v => { D.Marca = v; Mudou(); }, ("Ponto", "ponto"), ("Linha", "linha"), ("Nenhuma", "nenhuma"));
        if (D.Fixados == null) return; // a barra nova nunca foi ligada
        var f = Cartao("Programas fixados");
        f.Children.Add(new TextBlock { Text = "Dica: você também pode arrastar um programa ou arquivo para cima da barra.", FontSize = 12, Foreground = Suave, Margin = new Thickness(0, 0, 0, 6) });
        for (int i = 0; i < D.Fixados.Count; i++)
        {
            int n = i;
            var a = D.Fixados[i];
            var d = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var bts = new StackPanel { Orientation = Orientation.Horizontal };
            DockPanel.SetDock(bts, System.Windows.Controls.Dock.Right);
            void Trocar(int para) { D.Fixados.RemoveAt(n); D.Fixados.Insert(para, a); Mudou(); Redesenhar(); }
            Mini(bts, "\uE70E", "Subir " + a.Nome, n > 0, () => Trocar(n - 1));
            Mini(bts, "\uE70D", "Descer " + a.Nome, n < D.Fixados.Count - 1, () => Trocar(n + 1));
            Mini(bts, "\uE711", "Tirar " + a.Nome, true, () => { D.Fixados.RemoveAt(n); Mudou(); Redesenhar(); });
            d.Children.Add(bts);
            d.Children.Add(new Image { Source = Programas.Icone(a.Alvo), Width = 24, Height = 24, Margin = new Thickness(0, 0, 12, 0) });
            d.Children.Add(new TextBlock { Text = a.Nome, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            f.Children.Add(d);
        }
        Botao(Linha(f), "Adicionar programa", () => new Escolher((nome, alvo) =>
        {
            if (D.Fixados.Any(x => x.Alvo == alvo)) return; // já está na barra
            D.Fixados.Add(new Atalho { Nome = nome, Alvo = alvo });
            Mudou();
            if (IsLoaded) Redesenhar();
        }).Show(), cfg.Destaque);
    }

    // Notch e ilha ocupam o mesmo lugar da tela, então ligar um desliga o outro
    void LigarTopo(Panel c, string titulo, string sobre, string qual)
    {
        Chave(c, titulo, sobre, cfg.NotchAtivo && cfg.NotchEstilo == qual, v =>
        {
            if (v) cfg.NotchEstilo = qual;
            cfg.NotchAtivo = v; cfg.Salvar(); notch.Formato(); Redesenhar();
        });
    }

    void CoresTopo(Panel c, Func<string> atual, Action<string> usar)
    {
        var l = Linha(c, "Cor do fundo");
        foreach (var cor in new[] { "#000000", "#18181E", "#1E1B4B", "#0C2A3F", "#0B3B24", "#431407", "#4A0D2B" }) Bolinha(l, cor, () => { usar(cor); cfg.Salvar(); notch.Formato(); });
        Botao(l, "Mais cores", () => PedirCor(atual(), v => { usar(v); notch.Formato(); }, v => { usar(v); notch.Formato(); }));
    }

    void AvisoBateria(Panel c) => Chave(c, "Avisar quando a bateria chegar a 20%", null, cfg.AvisoBateria, v => { cfg.AvisoBateria = v; cfg.Salvar(); });

    void PagNotch()
    {
        Titulo("Notch", "Preso no topo da tela, com música, relógio, notas e sistema.");
        var c = Cartao();
        LigarTopo(c, "Usar o notch", "Desliga a ilha dinâmica, porque os dois ficam no mesmo lugar.", "notch");
        Chave(c, "Virar uma linha fina quando tiver janela embaixo", "Assim não cobre as abas do navegador. Deixe o mouse na linha para abrir. Com a barra nova em cima, ele sempre fica fino para não cobrir os ícones.", cfg.NotchEncolher, v => { cfg.NotchEncolher = v; cfg.Salvar(); });
        AvisoBateria(c);
        c = Cartao("Tamanho e cor");
        Regua(c, "Largura", 150, 420, "px", cfg.NotchLargura, v => { cfg.NotchLargura = (int)v; notch.Formato(); });
        Regua(c, "Altura", 24, 56, "px", cfg.NotchAltura, v => { cfg.NotchAltura = (int)v; notch.Formato(); });
        Regua(c, "Arredondamento", 0, 100, "%", cfg.NotchCanto, v => { cfg.NotchCanto = (int)v; notch.Formato(); });
        Regua(c, "Fundo", 30, 100, "%", cfg.NotchFundo, v => { cfg.NotchFundo = (int)v; notch.Formato(); });
        CoresTopo(c, () => cfg.NotchCor, v => cfg.NotchCor = v);
    }

    void PagIlha()
    {
        Titulo("Ilha dinâmica", "Uma pílula solta no topo, que cresce sozinha para mostrar o que está acontecendo.");
        var c = Cartao();
        LigarTopo(c, "Usar a ilha dinâmica", "Desliga o notch, porque os dois ficam no mesmo lugar.", "ilha");
        Chave(c, "Virar uma linha fina quando tiver janela embaixo", "Assim não cobre as abas do navegador. Deixe o mouse na linha para abrir. Com a barra nova em cima, ela sempre fica fina para não cobrir os ícones.", cfg.IlhaEncolher, v => { cfg.IlhaEncolher = v; cfg.Salvar(); });
        AvisoBateria(c);
        c = Cartao("Crescer quando");
        Chave(c, "A música trocar", null, cfg.IlhaAvisoMusica, v => { cfg.IlhaAvisoMusica = v; cfg.Salvar(); });
        Chave(c, "O volume mudar", null, cfg.IlhaAvisoVolume, v => { cfg.IlhaAvisoVolume = v; cfg.Salvar(); notch.Formato(); });
        Chave(c, "Ligar ou tirar o carregador", null, cfg.IlhaAvisoCarregador, v => { cfg.IlhaAvisoCarregador = v; cfg.Salvar(); notch.Formato(); });
        Regua(c, "Tempo na tela (100% é o normal)", 50, 300, "%", cfg.IlhaTempo, v => cfg.IlhaTempo = (int)v, 10);
        c = Cartao("Tamanho e cor");
        Regua(c, "Largura (sem nada tocando, ela fica com a metade)", 200, 420, "px", cfg.IlhaLargura, v => { cfg.IlhaLargura = (int)v; notch.Formato(); });
        Regua(c, "Altura", 24, 56, "px", cfg.IlhaAltura, v => { cfg.IlhaAltura = (int)v; notch.Formato(); });
        Regua(c, "Distância do topo", 0, 40, "px", cfg.IlhaDistancia, v => { cfg.IlhaDistancia = (int)v; notch.Formato(); });
        Regua(c, "Fundo", 30, 100, "%", cfg.IlhaFundo, v => { cfg.IlhaFundo = (int)v; notch.Formato(); });
        CoresTopo(c, () => cfg.IlhaCor, v => cfg.IlhaCor = v);
    }

    void Original()
    {
        Titulo("Barra do Windows", "Opções da barra original. Elas valem quando a barra nova está desligada.");
        var c = Cartao();
        Reg(c, "Posição dos ícones", Barra.Avancado, "TaskbarAl", 1, ("Esquerda", 0), ("Centro", 1));
        Reg(c, "Tamanho dos ícones", Barra.Avancado, "IconSizePreference", 2, ("Normal", 1), ("Pequeno", 0), ("Pequeno só se encher", 2));
        Reg(c, "Pesquisa", Barra.Pesquisa, "SearchboxTaskbarMode", 2, ("Sem", 0), ("Ícone", 1), ("Ícone e texto", 3), ("Caixa", 2));
        Reg(c, "Juntar janelas do mesmo programa", Barra.Avancado, "TaskbarGlomLevel", 0, ("Sempre", 0), ("Se encher", 1), ("Nunca", 2));
        Reg(c, "Tema do Windows na barra e no menu Iniciar", Barra.Tema, "SystemUsesLightTheme", 1, ("Escuro", 0), ("Claro", 1));
        c = Cartao();
        Chave(c, "Botão de visão de tarefas", null, Barra.Ler(Barra.Avancado, "ShowTaskViewButton", 1) == 1, v => barra.Definir(Barra.Avancado, "ShowTaskViewButton", v ? 1 : 0));
        Chave(c, "Segundos no relógio", null, Barra.Ler(Barra.Avancado, "ShowSecondsInSystemClock", 0) == 1, v => barra.Definir(Barra.Avancado, "ShowSecondsInSystemClock", v ? 1 : 0));
        if (!D.Ativa) Chave(c, "Ocultar automaticamente", null, Barra.OcultarAuto, v => barra.DefinirOcultar(v));
    }

    void Geral()
    {
        Titulo("Geral", null);
        var c = Cartao();
        Chave(c, "Iniciar junto com o Windows", "Ao ligar o computador, a barra já aparece sozinha, sem abrir este painel.", ComWindows.Ligado, ComWindows.Ligar);
        c = Cartao("Atalhos do teclado");
        c.Children.Add(new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Suave, LineHeight = 24,
            Text = "Ctrl+Alt+B  esconde ou mostra a barra\nCtrl+Alt+N  abre o notch" + (notch.TeclasOk ? "" : "\nOutro programa já usa um desses atalhos, então ele pode não funcionar.") });
        c = Cartao("Voltar atrás");
        c.Children.Add(new TextBlock { Text = "Desliga a barra nova e devolve a do Windows como era antes do programa.", Foreground = Suave, TextWrapping = TextWrapping.Wrap });
        var l = Linha(c);
        Botao(l, "Restaurar a barra original", () => { ligarDock(false); barra.RestaurarTudo(); Redesenhar(); });
        Botao(l, "Fechar o programa", () => Application.Current.Shutdown());
        c = Cartao("Desinstalar");
        c.Children.Add(new TextBlock { Text = "Devolve a barra do Windows e apaga o programa do computador. Outros arquivos que estiverem na mesma pasta não são apagados.", Foreground = Suave, TextWrapping = TextWrapping.Wrap });
        Botao(Linha(c), "Desinstalar o BarIsland", Desinstala, "#DC2626");
    }

    /// <summary>Convite na primeira página, até a pessoa ligar ou dispensar.</summary>
    void ConviteInicio()
    {
        if (cfg.DispensouInicio || !D.Ativa || ComWindows.Ligado) return;
        var c = Cartao("Quer que a barra abra sozinha?");
        ((Border)c.Parent).BorderThickness = new Thickness(1);
        ((Border)c.Parent).SetResourceReference(Border.BorderBrushProperty, "Destaque");
        c.Children.Add(new TextBlock { Text = "Hoje, ao ligar o computador, volta a barra do Windows até você abrir o BarIsland. Com isto ligado, a sua barra já aparece pronta. Dá para mudar depois em Geral.", Foreground = Suave, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });
        var l = Linha(c);
        Botao(l, "Sim, abrir junto com o Windows", () =>
        {
            ComWindows.Ligar(true);
            c.Children.Clear();
            c.Children.Add(new TextBlock { Text = "✓  Pronto! A barra vai abrir sozinha quando você ligar o computador.", FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        }, cfg.Destaque);
        Botao(l, "Agora não", () => { cfg.DispensouInicio = true; cfg.Salvar(); Redesenhar(); });
    }

    void Desinstala()
    {
        if (MessageBox.Show(this, "Quer mesmo desinstalar o BarIsland?\n\nA barra do Windows volta ao normal e o programa é apagado.", "Desinstalar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        var tudo = MessageBox.Show(this, "Quer apagar também suas notas, tarefas, estilos e configurações?\n\nEscolha Não se pretende instalar de novo.", "Desinstalar", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.No);
        if (tudo is not (MessageBoxResult.Yes or MessageBoxResult.No)) return;

        ligarDock(false); barra.RestaurarTudo();
        ComWindows.Ligar(false);
        string exe = Environment.ProcessPath, pasta = AppContext.BaseDirectory;
        Desinstalar.Atalhos(new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs }.Select(Environment.GetFolderPath), exe);
        cfg.Salvar();
        if (Desinstalar.Apagar(pasta, System.IO.Path.GetFileName(exe), tudo == MessageBoxResult.Yes ? Config.Pastas : Array.Empty<string>()))
            MessageBox.Show(this, "Pronto. O programa vai fechar e terminar de se apagar em alguns segundos.", "Desinstalar");
        else
            MessageBox.Show(this, "A barra do Windows voltou ao normal. Para terminar, apague esta pasta:\n\n" + pasta, "Desinstalar");
        Application.Current.Shutdown();
    }

    // ---------- peças ----------
    void Mudou() { cfg.SalvarLogo(); mudouDock(); }
    static SolidColorBrush Cor(string c) => new(Barra.LerCor(c));
    Brush Suave => (Brush)FindResource("Suave");

    void Titulo(string t, string sub)
    {
        Pagina.Children.Add(new TextBlock { Text = t, FontSize = 26, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
        if (sub != null) Pagina.Children.Add(new TextBlock { Text = sub, Foreground = Suave, TextWrapping = TextWrapping.Wrap });
        Pagina.Children.Add(new Border { Height = 16 });
    }

    StackPanel Cartao(string titulo = null)
    {
        var s = new StackPanel();
        if (titulo != null) s.Children.Add(new TextBlock { Text = titulo, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
        Pagina.Children.Add(new Border { Background = Cor("#1C1C22"), CornerRadius = new CornerRadius(14), Padding = new Thickness(20, 14, 20, 14), Margin = new Thickness(0, 0, 0, 14), Child = s });
        return s;
    }

    void PedirBarra()
    {
        if (D.Ativa) return;
        var c = Cartao();
        c.Children.Add(new TextBlock { Text = "Estas opções são da barra nova, que está desligada.", Margin = new Thickness(0, 0, 0, 4) });
        Botao(Linha(c), "Ligar a barra nova", () => { ligarDock(true); Redesenhar(); }, cfg.Destaque);
    }

    WrapPanel Linha(Panel p, string rotulo = null)
    {
        if (rotulo != null) p.Children.Add(new TextBlock { Text = rotulo, Foreground = Suave, Margin = new Thickness(0, 10, 0, 2) });
        var w = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        p.Children.Add(w);
        return w;
    }

    void Botao(Panel p, string nome, Action a, string cor = "#33333D")
    {
        var b = new Button { Content = nome, Margin = new Thickness(0, 0, 8, 8), Background = Cor(cor) };
        if (App.Clara(((SolidColorBrush)b.Background).Color)) b.Foreground = Cor("#17171C");
        b.Click += (_, _) => a();
        p.Children.Add(b);
    }

    void Bolinha(Panel p, string cor, Action a)
    {
        var b = new Button { Width = 34, Height = 34, Margin = new Thickness(0, 0, 8, 8), Background = Cor(cor), ToolTip = cor };
        b.Click += (_, _) => a();
        p.Children.Add(b);
    }

    void Mini(Panel p, string g, string nome, bool pode, Action a)
    {
        var b = new Button { Content = g, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 11, Padding = new Thickness(9, 7, 9, 7), Margin = new Thickness(5, 0, 0, 0), ToolTip = nome, IsEnabled = pode, Opacity = pode ? 1 : 0.35 };
        AutomationProperties.SetName(b, nome);
        b.Click += (_, _) => a();
        p.Children.Add(b);
    }

    void Chave(Panel p, string nome, string sub, bool valor, Action<bool> mudar)
    {
        var d = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        var c = new CheckBox { IsChecked = valor, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(c, nome);
        c.Checked += (_, _) => mudar(true);
        c.Unchecked += (_, _) => mudar(false);
        DockPanel.SetDock(c, System.Windows.Controls.Dock.Right);
        d.Children.Add(c);
        var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        t.Children.Add(new TextBlock { Text = nome });
        if (sub != null) t.Children.Add(new TextBlock { Text = sub, FontSize = 12, Foreground = Suave, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 12, 0) });
        d.Children.Add(t);
        p.Children.Add(d);
    }

    void Regua(Panel p, string nome, double min, double max, string un, double valor, Action<double> mudar, double passo = 1)
    {
        var s = new Slider { Minimum = min, Maximum = max, Value = valor, TickFrequency = passo, IsSnapToTickEnabled = true, SmallChange = passo, LargeChange = passo * 5, Margin = new Thickness(0, 2, 0, 4) };
        AutomationProperties.SetName(s, nome);
        var d = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
        var lado = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(lado, System.Windows.Controls.Dock.Right);
        var n = new TextBox { Text = $"{valor:0}", Width = 56, TextAlignment = TextAlignment.Center, Padding = new Thickness(4, 3, 4, 3), Margin = new Thickness(5, 0, 5, 0) };
        AutomationProperties.SetName(n, nome + ", número");
        void Digitou()
        {
            if (double.TryParse(n.Text, out double v)) s.Value = Math.Clamp(v, min, max);
            n.Text = $"{s.Value:0}";
        }
        n.LostFocus += (_, _) => Digitou();
        n.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Digitou(); };
        Mini(lado, "\uE738", "Diminuir " + nome, true, () => s.Value -= passo);
        lado.Children.Add(n);
        Mini(lado, "\uE710", "Aumentar " + nome, true, () => s.Value += passo);
        ((Button)lado.Children[2]).Margin = new Thickness(0);
        lado.Children.Add(new TextBlock { Text = un, Width = 22, Foreground = Suave, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) });
        d.Children.Add(lado);
        d.Children.Add(new TextBlock { Text = nome, VerticalAlignment = VerticalAlignment.Center });
        p.Children.Add(d);
        s.ValueChanged += (_, _) => { mudar(s.Value); n.Text = $"{s.Value:0}"; Mudou(); };
        p.Children.Add(s);
    }

    void Reg(Panel p, string nome, string chave, string valor, int padrao, params (string, int)[] ops) =>
        Escolha(p, nome, Barra.Ler(chave, valor, padrao), v => barra.Definir(chave, valor, v), ops);

    void Escolha<T>(Panel p, string rotulo, T atual, Action<T> mudar, params (string nome, T valor)[] ops)
    {
        var w = Linha(p, rotulo);
        string grupo = Guid.NewGuid().ToString();
        foreach (var (nome, valor) in ops)
        {
            var r = new RadioButton { Content = nome, Style = (Style)FindResource("Escolha"), GroupName = grupo, IsChecked = Equals(valor, atual), Margin = new Thickness(0, 0, 8, 6) };
            r.Checked += (_, _) => mudar(valor);
            w.Children.Add(r);
        }
    }

    public static void BarraEscura(Window w)
    {
        int sim = 1;
        DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 20, ref sim, 4);
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
}
