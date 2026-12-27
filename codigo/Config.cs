using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MinhaBarra;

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
    public int NotchLargura { get; set; } = 230;
    public int NotchAltura { get; set; } = 30;
    public int NotchCanto { get; set; } = 55;
    public int NotchFundo { get; set; } = 100;
    public string NotchCor { get; set; } = "#000000";
    public DockCfg Dock { get; set; } = new();
    public string Destaque { get; set; } = "#7C3AED";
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

    static readonly string Pasta = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MinhaBarra");
    static string Arquivo => Path.Combine(Pasta, "config.json");

    public static Config Carregar()
    {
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
            c.Dock.Arredondar ??= Math.Clamp(c.Dock.Canto * 200 / (c.Dock.Tamanho + 14), 0, 100);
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

    public void GuardarEstilo(string nome)
    {
        var f = Copiar(Dock);
        f.Fixados = null; f.OcultarAntes = null;
        Estilos.RemoveAll(e => e.Nome == nome);
        Estilos.Add(new Estilo { Nome = nome, Forma = f, ModoCor = ModoCor, Cor = Cor, Cor2 = Cor2, Destaque = Destaque });
        Salvar();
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
