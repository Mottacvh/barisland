using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BarIsland;

public class Tarefa
{
    public string Texto { get; set; } = "";
    public bool Feita { get; set; }
    public DateTime? Quando { get; set; }
    public bool Avisado { get; set; }
}

public class Atalho
{
    public string Nome { get; set; } = "";
    public string Alvo { get; set; } = "";
}

/// <summary>Opções da barra nova.</summary>
public class DockCfg
{
    public bool Ativa { get; set; }
    public string Borda { get; set; } = "baixo"; // baixo, cima, esquerda, direita
    public double Lugar { get; set; } = 50;      // 0 a 100, ao longo da borda
    public int Tamanho { get; set; } = 44;
    public int Canto { get; set; } = 20;
    public int Margem { get; set; } = 10;
    public int Espaco { get; set; } = 6;
    public int Fundo { get; set; } = 88;
    public bool Inteira { get; set; }
    public int? Arredondar { get; set; }         // 0 a 100%; null = vem do Canto da versão anterior
    public bool CantosSeparados { get; set; }
    public int[] Cantos { get; set; } = { 70, 70, 70, 70 }; // cima-esq, cima-dir, baixo-dir, baixo-esq
    public int Folga { get; set; } = 7;          // espaço entre os ícones e a beirada da barra
    public int Icone { get; set; } = 72;         // tamanho do desenho dentro do espaço dele, em %
    public int IconeCanto { get; set; }          // 0 a 100%
    public int ContornoPx { get; set; } = 1;
    public string ContornoCor { get; set; } = "";
    public int ZoomForca { get; set; } = 30;
    public int Demora { get; set; } = 600;       // ms até se esconder
    public string Marca { get; set; } = "ponto"; // ponto, linha, nenhuma
    public bool Segundos { get; set; }
    public bool Data { get; set; } = true;
    public bool Hora12 { get; set; }
    // Efeitos
    public bool Onda { get; set; }                    // os vizinhos também crescem
    public string Clique { get; set; } = "nenhum";    // nenhum, pular, pulsar, girar, confete
    public string Entrada { get; set; } = "deslizar"; // deslizar, sumir, crescer
    public int Velocidade { get; set; } = 200;
    public string Aura { get; set; } = "nenhuma";     // nenhuma, sombra, neon
    public int AuraForca { get; set; } = 50;
    public string AuraCor { get; set; } = "";         // vazio = cor de destaque
    public bool ContornoBrilho { get; set; }          // o contorno acompanha a cor do brilho
    public bool Luz { get; set; }                     // reflexo que passa pela barra
    public bool ContornoGira { get; set; }            // contorno arco-íris em movimento
    public bool CorViva { get; set; }                 // não escurece a cor escolhida
    public bool TextoEscuro { get; set; }
    // Itens extras
    public bool Previa { get; set; } = true;
    public bool BotaoTarefas { get; set; }
    public bool BotaoMesa { get; set; }
    public bool BotaoLixeira { get; set; }
    public bool BotaoMusica { get; set; }
    public string IniciarEstilo { get; set; } = "quadrados";

    /// <summary>Volta forma e efeitos ao padrão, sem mexer nos itens nem em ocultar.</summary>
    public void Limpar()
    {
        var n = new DockCfg();
        Folga = n.Folga; Icone = n.Icone; IconeCanto = n.IconeCanto; ContornoPx = n.ContornoPx; ContornoCor = n.ContornoCor;
        Zoom = n.Zoom; ZoomForca = n.ZoomForca; Onda = n.Onda; Clique = n.Clique; Entrada = n.Entrada; Velocidade = n.Velocidade;
        Aura = n.Aura; AuraForca = n.AuraForca; AuraCor = n.AuraCor; ContornoBrilho = n.ContornoBrilho; Luz = n.Luz; ContornoGira = n.ContornoGira;
        CorViva = n.CorViva; TextoEscuro = n.TextoEscuro; CantosSeparados = false; Fundo = n.Fundo; Marca = n.Marca;
    }

    /// <summary>Põe tudo dentro dos limites. Protege contra arquivo de estilo estragado ou feito à mão.</summary>
    public void Ajustar()
    {
        static double N(double v, double a, double b) => double.IsFinite(v) ? Math.Clamp(v, a, b) : a;
        static int I(int v, int a, int b) => Math.Clamp(v, a, b);
        static string U(string v, params string[] ok) => ok.Contains(v) ? v : ok[0];
        Borda = U(Borda, "baixo", "cima", "esquerda", "direita");
        Lugar = N(Lugar, 0, 100); Tamanho = I(Tamanho, 24, 80); Margem = I(Margem, 0, 60); Espaco = I(Espaco, 0, 30); Fundo = I(Fundo, 0, 100);
        if (Arredondar is int r) Arredondar = I(r, 0, 100);
        Cantos = Cantos?.Length == 4 ? Cantos.Select(x => I(x, 0, 100)).ToArray() : new[] { 70, 70, 70, 70 };
        Folga = I(Folga, 0, 30); Icone = I(Icone, 40, 100); IconeCanto = I(IconeCanto, 0, 100); ContornoPx = I(ContornoPx, 0, 6);
        ZoomForca = I(ZoomForca, 5, 100); Demora = I(Demora, 100, 3000); Velocidade = I(Velocidade, 50, 1000); AuraForca = I(AuraForca, 5, 200);
        ContornoCor ??= ""; AuraCor ??= "";
        Marca = U(Marca, "ponto", "linha", "nenhuma");
        Clique = U(Clique, "nenhum", "pular", "pulsar", "girar", "confete");
        Entrada = U(Entrada, "deslizar", "sumir", "crescer");
        Aura = U(Aura, "nenhuma", "sombra", "neon");
        IniciarEstilo = U(IniciarEstilo, "quadrados", "bolinhas", "casa", "estrela", "coracao", "raio", "jogo");
    }
    public bool Zoom { get; set; } = true;
    public bool AutoOcultar { get; set; }
    public bool Iniciar { get; set; } = true;
    public bool Pesquisa { get; set; } = true;
    public bool Sistema { get; set; } = true;
    public bool Relogio { get; set; } = true;
    public List<Atalho> Fixados { get; set; }    // null = ainda não usou a barra nova
    public int? OcultarAntes { get; set; }       // "ocultar" da barra do Windows antes de ser trocada
}

/// <summary>Estilo que a pessoa salvou.</summary>
public class Estilo
{
    public string Nome { get; set; } = "";
    public DockCfg Forma { get; set; } = new();
    public string ModoCor { get; set; } = "padrao";
    public string Cor { get; set; } = "";
    public string Cor2 { get; set; } = "";
    public string Destaque { get; set; } = "";
}

public class Config
{
    public string ModoCor { get; set; } = "padrao"; // padrao, cor, arcoiris, horario
    public string Cor { get; set; } = "#7C3AED";
    public int Opacidade { get; set; } = 100;
    public bool NormalMaximizada { get; set; } // volta ao padrão quando há janela maximizada
    public string Cor2 { get; set; } = "#DB2777"; // segunda cor do degradê
    public List<Estilo> Estilos { get; set; } = new();
    public string NotchEstilo { get; set; } = "notch"; // notch, ilha
    public int IlhaDistancia { get; set; } = 8;
    public int IlhaLargura { get; set; } = 230;
    public int IlhaAltura { get; set; } = 30;
    public int IlhaFundo { get; set; } = 100;
    public string IlhaCor { get; set; } = "#000000";
    public bool IlhaEncolher { get; set; } = true;
    public bool IlhaAvisoMusica { get; set; } = true;
    public bool IlhaAvisoVolume { get; set; } = true;
    public bool IlhaAvisoCarregador { get; set; } = true;
    public int IlhaTempo { get; set; } = 100; // duração dos avisos, em % do normal
    public int NotchLargura { get; set; } = 230;
    public int NotchAltura { get; set; } = 30;
    public int NotchCanto { get; set; } = 55;
    public int NotchFundo { get; set; } = 100;
    public string NotchCor { get; set; } = "#000000";
    public DockCfg Dock { get; set; } = new();
    public string Destaque { get; set; } = "#7C3AED";
    public List<string> CoresRecentes { get; set; } = new();
    public bool AvisoBateria { get; set; } = true;
    public bool NotchAtivo { get; set; } = true;
    public bool NotchEncolher { get; set; } = true;
    public string Nota { get; set; } = "";
    public List<Tarefa> Tarefas { get; set; } = new();
    public List<Atalho> Atalhos { get; set; } = new()
    {
        new() { Nome = "Arquivos", Alvo = @"C:\Windows\explorer.exe" },
        new() { Nome = "Calculadora", Alvo = @"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App" },
        new() { Nome = "Ajustes", Alvo = @"shell:AppsFolder\windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel" },
        new() { Nome = "Spotify", Alvo = @"shell:AppsFolder\SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify" },
        new() { Nome = "WhatsApp", Alvo = @"shell:AppsFolder\5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App" },
    };
    // Valores do Windows antes da primeira mudança, para poder restaurar (null = não existia)
    public Dictionary<string, int?> Originais { get; set; } = new();

    /// <summary>Usado nos testes: nunca grava em disco.</summary>
    [JsonIgnore] public bool SoMemoria { get; set; }

    /// <summary>Onde ficam as configurações, inclusive as do nome antigo.</summary>
    public static string[] Pastas => new[] { Pasta, Path.Combine(Path.GetDirectoryName(Pasta), "MinhaBarra") };
    static readonly string Pasta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BarIsland");
    static string Arquivo => Path.Combine(Pasta, "config.json");

    public static Config Carregar()
    {
        // O programa se chamava Minha Barra: na primeira vez, traz as configurações de lá
        try
        {
            string novo = Path.Combine(Pasta, "config.json"), velho = Path.Combine(Path.GetDirectoryName(Pasta), "MinhaBarra", "config.json");
            if (!File.Exists(novo) && File.Exists(velho)) { Directory.CreateDirectory(Pasta); File.Copy(velho, novo); }
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        if (!File.Exists(Arquivo))
        {
            // Primeira vez: só mostra atalhos de programas que existem neste PC
            var novo = new Config();
            novo.Atalhos.RemoveAll(a => Programas.Icone(a.Alvo) == null);
            return novo;
        }
        try
        {
            var c = JsonSerializer.Deserialize<Config>(File.ReadAllText(Arquivo)) ?? new Config();
            // Atalhos da primeira versão, que não tinham ícone
            foreach (var a in c.Atalhos.Where(a => a.Alvo is "ms-settings:" or "spotify:" or "whatsapp:" or @"C:\Windows\System32\calc.exe"))
                a.Alvo = new Config().Atalhos.First(n => n.Nome == (a.Alvo switch { "ms-settings:" => "Ajustes", "spotify:" => "Spotify", "whatsapp:" => "WhatsApp", _ => "Calculadora" })).Alvo;
            c.Dock ??= new();
            c.Dock.Arredondar ??= Math.Clamp(c.Dock.Canto * 200 / (c.Dock.Tamanho + 14), 0, 100);
            c.Dock.Ajustar();
            return c;
        }
        catch
        {
            // Arquivo estragado: guarda uma cópia em vez de perder as notas
            File.Copy(Arquivo, Arquivo + ".estragado", true);
            return new Config();
        }
    }

    static DockCfg Copiar(DockCfg d) => JsonSerializer.Deserialize<DockCfg>(JsonSerializer.Serialize(d));

    /// <summary>Copia a forma e as cores de agora.</summary>
    public Estilo TirarEstilo(string nome)
    {
        var f = Copiar(Dock);
        f.Fixados = null; f.OcultarAntes = null;
        return new Estilo { Nome = nome, Forma = f, ModoCor = ModoCor, Cor = Cor, Cor2 = Cor2, Destaque = Destaque };
    }

    public void GuardarEstilo(Estilo e)
    {
        Estilos.RemoveAll(x => x.Nome == e.Nome);
        Estilos.Add(e);
        Salvar();
    }

    public static void Exportar(Estilo e, string arq) => File.WriteAllText(arq, JsonSerializer.Serialize(e, new JsonSerializerOptions { WriteIndented = true }));

    /// <summary>Lê um estilo de outra pessoa. Só forma e cores: programas fixados do arquivo são ignorados.</summary>
    public static Estilo Importar(string arq)
    {
        string txt = File.ReadAllText(arq);
        using (var j = JsonDocument.Parse(txt))
            if (j.RootElement.ValueKind != JsonValueKind.Object || !j.RootElement.TryGetProperty("Forma", out _)) throw new JsonException();
        var e = JsonSerializer.Deserialize<Estilo>(txt);
        if (e?.Forma == null) throw new JsonException();
        e.Forma.Fixados = null; e.Forma.OcultarAntes = null; e.Forma.Ativa = false;
        e.Forma.Arredondar ??= 70;
        e.Forma.Ajustar();
        e.Nome = string.IsNullOrWhiteSpace(e.Nome) ? Path.GetFileNameWithoutExtension(arq) : e.Nome.Length > 24 ? e.Nome[..24] : e.Nome;
        e.ModoCor ??= "padrao"; e.Cor ??= "#7C3AED"; e.Cor2 ??= "#DB2777"; e.Destaque ??= "#7C3AED";
        return e;
    }

    /// <summary>Aplica a forma e as cores, sem mexer nos programas fixados.</summary>
    public void UsarEstilo(Estilo e)
    {
        var f = Copiar(e.Forma);
        f.Ativa = Dock.Ativa; f.Fixados = Dock.Fixados; f.OcultarAntes = Dock.OcultarAntes;
        Dock = f;
        ModoCor = e.ModoCor; Cor = e.Cor; Cor2 = e.Cor2; Destaque = e.Destaque;
        Salvar();
    }

    System.Windows.Threading.DispatcherTimer depois;

    /// <summary>Salva daqui a pouco. Para controles que mudam muitas vezes seguidas.</summary>
    public void SalvarLogo()
    {
        if (depois == null)
        {
            depois = new() { Interval = TimeSpan.FromMilliseconds(500) };
            depois.Tick += (_, _) => Salvar();
        }
        depois.Stop(); depois.Start();
    }

    public void Salvar()
    {
        if (SoMemoria) return;
        depois?.Stop();
        try
        {
            Directory.CreateDirectory(Pasta);
            File.WriteAllText(Arquivo + ".tmp", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(Arquivo + ".tmp", Arquivo, true);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
